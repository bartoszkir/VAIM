using Marketplace.Clients;
using Marketplace.Exceptions;
using Marketplace.Models;
using Marketplace.Persistence;
using Marketplace.Persistence.Entities;
using Marketplace.Prompts;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Services;

public interface IPromptService
{
    Task<IReadOnlyList<PromptDto>> GetAllAsync(PromptType? type = null, ToolType? toolType = null, List<Guid>? tagIds = null, CancellationToken ct = default);
    Task<PagedResult<PromptDto>> GetPagedAsync(int page, int pageSize, PromptType? type = null, ToolType? toolType = null, List<Guid>? tagIds = null, CancellationToken ct = default);
    Task<PromptDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<PromptDto> CreateAsync(PromptCreateRequest request, Guid authorId, CancellationToken ct = default);
    Task<PromptDto> CreateWithPromptAsync(PromptCreateFromMarkdownRequest promptCreateFromMarkdownRequest, Guid authorId, CancellationToken ct = default);
    Task<PromptDto> UpdateAsync(Guid id, PromptUpdateRequest request, CancellationToken ct = default);
    Task AddLikeAsync(Guid promptId, Guid userId, CancellationToken ct = default);
    Task RemoveLikeAsync(Guid promptId, Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> GetMyLikedPromptIdsAsync(Guid userId, CancellationToken ct = default);
}

internal sealed class PromptService(MarketplaceContext context, IPromptParserClient promptParserClient, IPromptParserPromptBuilder promptParserPromptBuilder) : IPromptService
{
    public async Task<IReadOnlyList<PromptDto>> GetAllAsync(PromptType? type = null, ToolType? toolType = null, List<Guid>? tagIds = null, CancellationToken ct = default)
    {
        var prompts = await context.Prompts
            .AsNoTracking()
            .Where(p => p.IsPublic)
            .Where(p => type == null || p.Type == type)
            .Where(p => toolType == null || p.ToolTypes.Contains(toolType.Value))
            .Where(p => tagIds == null || tagIds.Count == 0 || p.PromptTags.Any(pt => tagIds.Contains(pt.TagId)))
            .OrderByDescending(p => p.CreatedAt)
            .Include(p => p.PromptTags).ThenInclude(pt => pt.Tag)
            .Include(p => p.Likes)
            .AsSplitQuery()
            .ToListAsync(ct);

        return prompts.Select(ToDto).ToList();
    }

    public async Task<PagedResult<PromptDto>> GetPagedAsync(int page, int pageSize, PromptType? type = null, ToolType? toolType = null, List<Guid>? tagIds = null, CancellationToken ct = default)
    {
        var baseQuery = context.Prompts
            .AsNoTracking()
            .Where(p => p.IsPublic)
            .Where(p => type == null || p.Type == type)
            .Where(p => toolType == null || p.ToolTypes.Contains(toolType.Value))
            .Where(p => tagIds == null || tagIds.Count == 0 || p.PromptTags.Any(pt => tagIds.Contains(pt.TagId)));

        var totalCount = await baseQuery.CountAsync(ct);

        var prompts = await baseQuery
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(p => p.PromptTags).ThenInclude(pt => pt.Tag)
            .Include(p => p.Likes)
            .AsSplitQuery()
            .ToListAsync(ct);

        return new PagedResult<PromptDto>(
            Items: prompts.Select(ToDto).ToList(),
            TotalCount: totalCount,
            Page: page,
            PageSize: pageSize);
    }

    public async Task<PromptDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var prompt = await context.Prompts
            .AsNoTracking()
            .Include(p => p.PromptTags).ThenInclude(pt => pt.Tag)
            .Include(p => p.Likes)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (prompt is null) return null;

        return ToDto(prompt);
    }

    public async Task<PromptDto> CreateAsync(PromptCreateRequest request, Guid authorId, CancellationToken ct = default)
    {
        var tagIds = request.TagIds ?? [];
        var tags = tagIds.Count > 0
            ? await context.Tags.AsNoTracking().Where(t => tagIds.Contains(t.Id)).ToListAsync(ct)
            : [];

        var prompt = new PromptEntity
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            Content = request.Content,
            AuthorId = authorId,
            IsPublic = true,
            Type = request.Type,
            ToolTypes = request.ToolTypes,
            CreatedAt = DateTime.UtcNow,
            PromptTags = tags.Select(t => new PromptTagEntity { TagId = t.Id }).ToList()
        };

        context.Prompts.Add(prompt);
        await context.SaveChangesAsync(ct);

        return new PromptDto(
            prompt.Id,
            prompt.Name,
            prompt.Description,
            prompt.Content,
            prompt.AuthorId,
            "Unknown",
            prompt.IsPublic,
            prompt.Type,
            prompt.ToolTypes,
            prompt.CreatedAt,
            prompt.UpdatedAt,
            tags.Select(t => new TagDto(t.Id, t.Name)).ToList(),
            LikesCount: 0);
    }

    public async Task<PromptDto> CreateWithPromptAsync(PromptCreateFromMarkdownRequest promptCreateFromMarkdownRequest, Guid authorId, CancellationToken ct = default)
    {
        var existingTags = await context.Tags.AsNoTracking().ToListAsync(ct);
        var promptMessage = promptParserPromptBuilder.Build(promptCreateFromMarkdownRequest.MarkdownText, existingTags.Select(x => x.Name).ToList());

        var parsedResult = await promptParserClient.ParseAsync(promptMessage, ct);

        if (parsedResult.IsFailed)
            throw new InvalidOperationException($"Failed to parse the prompt. Reason: {parsedResult.Errors}");

        var parsed = parsedResult.Value;
        var resolvedTags = ResolveTags(parsed.Tags, existingTags);

        var newPrompt = new PromptEntity
        {
            Id = Guid.NewGuid(),
            Name = parsed.Title,
            Description = parsed.Description,
            Content = promptCreateFromMarkdownRequest.MarkdownText,
            AuthorId = authorId,
            IsPublic = true,
            Type = promptCreateFromMarkdownRequest.Type,
            ToolTypes = promptCreateFromMarkdownRequest.ToolTypes,
            CreatedAt = DateTime.UtcNow,
            PromptTags = resolvedTags.Select(t => new PromptTagEntity { TagId = t.Id }).ToList()
        };

        context.Prompts.Add(newPrompt);
        await context.SaveChangesAsync(ct);

        return new PromptDto(
            newPrompt.Id,
            newPrompt.Name,
            newPrompt.Description,
            newPrompt.Content,
            newPrompt.AuthorId,
            "Unknown",
            newPrompt.IsPublic,
            newPrompt.Type,
            newPrompt.ToolTypes,
            newPrompt.CreatedAt,
            newPrompt.UpdatedAt,
            resolvedTags.Select(t => new TagDto(t.Id, t.Name)).ToList(),
            LikesCount: 0);
    }

    private List<TagEntity> ResolveTags(List<ParsedTagDto> parsedTags, List<TagEntity> existingTags)
    {
        var resolvedTags = new List<TagEntity>();

        foreach (var parsedTag in parsedTags)
        {
            if (parsedTag.NewTag)
            {
                var newTag = new TagEntity { Id = Guid.NewGuid(), Name = parsedTag.Name };
                context.Tags.Add(newTag);
                resolvedTags.Add(newTag);
            }
            else
            {
                var existing = existingTags.FirstOrDefault(t =>
                    string.Equals(t.Name, parsedTag.Name, StringComparison.OrdinalIgnoreCase));

                if (existing is not null)
                    resolvedTags.Add(existing);
            }
        }

        return resolvedTags;
    }

    public async Task<PromptDto> UpdateAsync(Guid id, PromptUpdateRequest request, CancellationToken ct = default)
    {
        var prompt = await context.Prompts
            .Include(p => p.PromptTags)
            .FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new EntityNotFoundException($"Prompt {id} not found.");

        var tagIds = request.TagIds ?? [];
        var tags = tagIds.Count > 0
            ? await context.Tags.AsNoTracking().Where(t => tagIds.Contains(t.Id)).ToListAsync(ct)
            : [];

        var likesCount = await context.PromptLikes.CountAsync(l => l.PromptId == id, ct);

        prompt.Name = request.Name;
        prompt.Description = request.Description;
        prompt.Content = request.Content;
        prompt.IsPublic = request.IsPublic;
        prompt.Type = request.Type;
        prompt.ToolTypes = request.ToolTypes;
        prompt.UpdatedAt = DateTime.UtcNow;

        context.RemoveRange(prompt.PromptTags.ToList());
        prompt.PromptTags = tags.Select(t => new PromptTagEntity { PromptId = id, TagId = t.Id }).ToList();

        await context.SaveChangesAsync(ct);

        return new PromptDto(
            prompt.Id,
            prompt.Name,
            prompt.Description,
            prompt.Content,
            prompt.AuthorId,
            "Unknown",
            prompt.IsPublic,
            prompt.Type,
            prompt.ToolTypes,
            prompt.CreatedAt,
            prompt.UpdatedAt,
            tags.Select(t => new TagDto(t.Id, t.Name)).ToList(),
            LikesCount: likesCount);
    }

    public async Task AddLikeAsync(Guid promptId, Guid userId, CancellationToken ct = default)
    {
        var promptExists = await context.Prompts.AnyAsync(p => p.Id == promptId, ct);
        if (!promptExists)
            throw new EntityNotFoundException($"Prompt {promptId} not found.");

        var alreadyLiked = await context.PromptLikes
            .AnyAsync(l => l.PromptId == promptId && l.UserId == userId, ct);

        if (alreadyLiked)
            throw new ConflictException("You have already liked this prompt.");

        context.PromptLikes.Add(new PromptLikeEntity
        {
            PromptId = promptId,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync(ct);
    }

    public async Task RemoveLikeAsync(Guid promptId, Guid userId, CancellationToken ct = default)
    {
        var like = await context.PromptLikes
            .FirstOrDefaultAsync(l => l.PromptId == promptId && l.UserId == userId, ct)
            ?? throw new EntityNotFoundException($"Like not found for prompt {promptId}.");

        context.PromptLikes.Remove(like);
        await context.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> GetMyLikedPromptIdsAsync(Guid userId, CancellationToken ct = default)
    {
        return await context.PromptLikes
            .AsNoTracking()
            .Where(l => l.UserId == userId)
            .Select(l => l.PromptId)
            .ToListAsync(ct);
    }

    private static PromptDto ToDto(PromptEntity p) =>
        new(p.Id,
            p.Name,
            p.Description,
            p.Content,
            p.AuthorId,
            "Unknown",
            p.IsPublic,
            p.Type,
            p.ToolTypes,
            p.CreatedAt,
            p.UpdatedAt,
            p.PromptTags.Select(pt => new TagDto(pt.Tag.Id, pt.Tag.Name)).ToList(),
            p.Likes.Count);
}
