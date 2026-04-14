using Marketplace.Exceptions;
using Marketplace.Models;
using Marketplace.Persistence;
using Marketplace.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Services;

public interface ITagService
{
    Task<IReadOnlyList<TagDto>> GetAllAsync(CancellationToken ct = default);
    Task<TagDto> CreateAsync(TagCreateRequest request, CancellationToken ct = default);
    Task<TagDto> UpdateAsync(Guid id, TagUpdateRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

internal sealed class TagService(MarketplaceContext context) : ITagService
{
    public async Task<IReadOnlyList<TagDto>> GetAllAsync(CancellationToken ct = default)
    {
        return await context.Tags
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new TagDto(t.Id, t.Name))
            .ToListAsync(ct);
    }

    public async Task<TagDto> CreateAsync(TagCreateRequest request, CancellationToken ct = default)
    {
        var tag = new TagEntity
        {
            Id = Guid.NewGuid(),
            Name = request.Name
        };

        context.Tags.Add(tag);
        await context.SaveChangesAsync(ct);

        return new TagDto(tag.Id, tag.Name);
    }

    public async Task<TagDto> UpdateAsync(Guid id, TagUpdateRequest request, CancellationToken ct = default)
    {
        var tag = await context.Tags.FindAsync([id], ct)
            ?? throw new EntityNotFoundException($"Tag {id} not found.");

        tag.Name = request.Name;
        await context.SaveChangesAsync(ct);

        return new TagDto(tag.Id, tag.Name);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var tag = await context.Tags
            .Include(t => t.PromptTags)
            .FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new EntityNotFoundException($"Tag {id} not found.");

        if (tag.PromptTags.Count > 0)
            throw new ConflictException("Tag is in use by one or more prompts and cannot be deleted.");

        context.Tags.Remove(tag);
        await context.SaveChangesAsync(ct);
    }
}
