using System.IO.Compression;
using System.Text;
using Marketplace.Clients;
using Marketplace.Exceptions;
using Marketplace.Models;
using Marketplace.Persistence;
using Marketplace.Persistence.Entities;
using Marketplace.Prompts;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Services;

public interface IBundleService
{
    Task<PagedResult<BundleDto>> GetPagedAsync(int page, int pageSize, string? search, ToolType? toolType, List<Guid>? tagIds, CancellationToken ct = default);
    Task<BundleDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<BundleDto> CreateAsync(BundleCreateRequest request, Guid authorId, CancellationToken ct = default);
    Task<BundleDto> UpdateAsync(Guid id, BundleUpdateRequest request, CancellationToken ct = default);
    Task<BundleDto> GenerateAsync(BundleGenerateRequest request, Guid authorId, CancellationToken ct = default);
    Task<(Stream Stream, string FileName)> DownloadAsync(Guid bundleId, CancellationToken ct = default);
    Task<(Stream Stream, string FileName)> DownloadByArtifactIdsAsync(List<Guid> artifactIds, CancellationToken ct = default);
}

internal sealed class BundleService(
    MarketplaceContext context,
    IBundleGeneratorClient bundleGeneratorClient,
    IBundleGeneratorPromptBuilder bundleGeneratorPromptBuilder) : IBundleService
{
    public async Task<PagedResult<BundleDto>> GetPagedAsync(
        int page, int pageSize, string? search, ToolType? toolType, List<Guid>? tagIds,
        CancellationToken ct = default)
    {
        var query = context.Bundles.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(b => b.Name!.Contains(search) || b.Description!.Contains(search));

        if (toolType.HasValue)
            query = query.Where(b => b.ToolTypes.Contains(toolType.Value));

        if (tagIds is { Count: > 0 })
            query = query.Where(b => b.BundleTags.Any(bt => tagIds.Contains(bt.TagId)));

        var totalCount = await query.CountAsync(ct);

        var bundles = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(b => b.BundleArtifacts).ThenInclude(a => a.Prompt)
                .ThenInclude(p => p.PromptTags).ThenInclude(pt => pt.Tag)
            .Include(b => b.BundleTags).ThenInclude(bt => bt.Tag)
            .AsSplitQuery()
            .ToListAsync(ct);

        return new PagedResult<BundleDto>(
            Items: bundles.Select(ToDto).ToList(),
            TotalCount: totalCount,
            Page: page,
            PageSize: pageSize);
    }

    public async Task<BundleDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var bundle = await context.Bundles
            .AsNoTracking()
            .Include(b => b.BundleArtifacts).ThenInclude(a => a.Prompt)
                .ThenInclude(p => p.PromptTags).ThenInclude(pt => pt.Tag)
            .Include(b => b.BundleTags).ThenInclude(bt => bt.Tag)
            .AsSplitQuery()
            .FirstOrDefaultAsync(b => b.Id == id, ct);

        return bundle is null ? null : ToDto(bundle);
    }

    public async Task<BundleDto> CreateAsync(BundleCreateRequest request, Guid authorId, CancellationToken ct = default)
    {
        var prompts = await context.Prompts
            .AsNoTracking()
            .Include(p => p.PromptTags).ThenInclude(pt => pt.Tag)
            .Where(p => request.ArtifactIds.Contains(p.Id))
            .ToListAsync(ct);

        var tags = request.TagIds is { Count: > 0 }
            ? await context.Tags.AsNoTracking().Where(t => request.TagIds.Contains(t.Id)).ToListAsync(ct)
            : [];

        var bundle = new BundleEntity
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            AuthorId = authorId,
            CreatedAt = DateTime.UtcNow,
            IsDynamic = false,
            ToolTypes = request.ToolTypes ?? [],
            BundleArtifacts = prompts.Select(p => new BundleArtifactEntity { PromptId = p.Id }).ToList(),
            BundleTags = tags.Select(t => new BundleTagEntity { TagId = t.Id }).ToList()
        };

        context.Bundles.Add(bundle);
        await context.SaveChangesAsync(ct);

        bundle.BundleArtifacts = prompts.Select(p => new BundleArtifactEntity { BundleId = bundle.Id, PromptId = p.Id, Prompt = p }).ToList();
        bundle.BundleTags = tags.Select(t => new BundleTagEntity { BundleId = bundle.Id, TagId = t.Id, Tag = t }).ToList();

        return ToDto(bundle);
    }

    public async Task<BundleDto> UpdateAsync(Guid id, BundleUpdateRequest request, CancellationToken ct = default)
    {
        var bundle = await context.Bundles
            .Include(b => b.BundleArtifacts)
            .Include(b => b.BundleTags)
            .FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new EntityNotFoundException($"Bundle {id} not found.");

        var prompts = await context.Prompts
            .AsNoTracking()
            .Include(p => p.PromptTags).ThenInclude(pt => pt.Tag)
            .Where(p => request.ArtifactIds.Contains(p.Id))
            .ToListAsync(ct);

        var tags = request.TagIds is { Count: > 0 }
            ? await context.Tags.AsNoTracking().Where(t => request.TagIds.Contains(t.Id)).ToListAsync(ct)
            : [];

        bundle.Name = request.Name;
        bundle.Description = request.Description;
        bundle.ToolTypes = request.ToolTypes ?? [];
        bundle.UpdatedAt = DateTime.UtcNow;

        context.RemoveRange(bundle.BundleArtifacts.ToList());
        context.RemoveRange(bundle.BundleTags.ToList());

        bundle.BundleArtifacts = prompts.Select(p => new BundleArtifactEntity { BundleId = id, PromptId = p.Id }).ToList();
        bundle.BundleTags = tags.Select(t => new BundleTagEntity { BundleId = id, TagId = t.Id }).ToList();

        await context.SaveChangesAsync(ct);

        bundle.BundleArtifacts = prompts.Select(p => new BundleArtifactEntity { BundleId = id, PromptId = p.Id, Prompt = p }).ToList();
        bundle.BundleTags = tags.Select(t => new BundleTagEntity { BundleId = id, TagId = t.Id, Tag = t }).ToList();

        return ToDto(bundle);
    }

    public async Task<BundleDto> GenerateAsync(BundleGenerateRequest request, Guid authorId, CancellationToken ct = default)
    {
        var availablePrompts = await context.Prompts
            .AsNoTracking()
            .Where(p => p.IsPublic)
            .Select(p => new PromptSummary(p.Id, p.Name, p.Description))
            .ToListAsync(ct);

        var message = bundleGeneratorPromptBuilder.Build(request.Prompt, availablePrompts);
        var result = await bundleGeneratorClient.GenerateAsync(message, ct);

        if (result.IsFailed)
            throw new InvalidOperationException($"Bundle generation failed: {result.Errors}");

        var parsed = result.Value;
        var selectedIds = parsed.SelectedPromptIds
            .Where(s => Guid.TryParse(s, out _))
            .Select(Guid.Parse)
            .ToList();

        var prompts = await context.Prompts
            .AsNoTracking()
            .Include(p => p.PromptTags).ThenInclude(pt => pt.Tag)
            .Where(p => selectedIds.Contains(p.Id))
            .ToListAsync(ct);

        var bundle = new BundleEntity
        {
            Id = Guid.NewGuid(),
            Name = parsed.Name,
            Description = parsed.Description,
            AuthorId = authorId,
            CreatedAt = DateTime.UtcNow,
            IsDynamic = true,
            ToolTypes = [],
            BundleArtifacts = prompts.Select(p => new BundleArtifactEntity { PromptId = p.Id }).ToList(),
            BundleTags = []
        };

        context.Bundles.Add(bundle);
        await context.SaveChangesAsync(ct);

        bundle.BundleArtifacts = prompts.Select(p => new BundleArtifactEntity { BundleId = bundle.Id, PromptId = p.Id, Prompt = p }).ToList();

        return ToDto(bundle);
    }

    public async Task<(Stream Stream, string FileName)> DownloadAsync(Guid bundleId, CancellationToken ct = default)
    {
        var bundle = await context.Bundles
            .AsNoTracking()
            .Include(b => b.BundleArtifacts).ThenInclude(a => a.Prompt)
            .AsSplitQuery()
            .FirstOrDefaultAsync(b => b.Id == bundleId, ct)
            ?? throw new EntityNotFoundException($"Bundle {bundleId} not found.");

        var prompts = bundle.BundleArtifacts.Select(a => a.Prompt).ToList();
        var stream = CreateZip(prompts);
        var fileName = $"bundle-{bundleId}.zip";

        return (stream, fileName);
    }

    public async Task<(Stream Stream, string FileName)> DownloadByArtifactIdsAsync(List<Guid> artifactIds, CancellationToken ct = default)
    {
        var prompts = await context.Prompts
            .AsNoTracking()
            .Where(p => artifactIds.Contains(p.Id))
            .ToListAsync(ct);

        var stream = CreateZip(prompts);

        return (stream, "bundle-download.zip");
    }

    private static MemoryStream CreateZip(IEnumerable<PromptEntity> prompts)
    {
        var ms = new MemoryStream();
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var prompt in prompts)
            {
                var safeName = string.Concat(prompt.Name.Split(Path.GetInvalidFileNameChars()));
                if (string.IsNullOrWhiteSpace(safeName)) safeName = prompt.Id.ToString();

                var entry = archive.CreateEntry($"{safeName}.md", CompressionLevel.Fastest);
                using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                writer.Write($"# {prompt.Name}\n\n{prompt.Description}\n\n---\n\n{prompt.Content}");
            }
        }
        ms.Position = 0;
        return ms;
    }

    private static BundleDto ToDto(BundleEntity b) =>
        new(b.Id,
            b.Name,
            b.Description,
            b.AuthorId,
            AuthorDisplayName: "Unknown",
            b.CreatedAt,
            b.UpdatedAt,
            b.IsDynamic,
            b.ToolTypes.Count > 0 ? b.ToolTypes : null,
            b.BundleTags.Select(bt => new TagDto(bt.Tag.Id, bt.Tag.Name)).ToList(),
            b.BundleArtifacts.Select(a => new BundleArtifactDto(
                a.Prompt.Id,
                a.Prompt.Name,
                a.Prompt.Description,
                a.Prompt.Type,
                a.Prompt.ToolTypes.Count > 0 ? a.Prompt.ToolTypes : null,
                a.Prompt.PromptTags.Select(pt => new TagDto(pt.Tag.Id, pt.Tag.Name)).ToList()
            )).ToList());
}
