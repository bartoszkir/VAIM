using Marketplace.Clients;
using Marketplace.Models;
using Marketplace.Persistence;
using Marketplace.Persistence.Entities;
using Marketplace.Prompts;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Services;

public interface ISearchService
{
    Task<SearchResult> SearchAsync(string query, CancellationToken ct = default);
}

internal sealed class SearchService(
    MarketplaceContext context,
    IAiSearchClient aiSearchClient,
    ISearchPromptBuilder searchPromptBuilder) : ISearchService
{
    private const int SimpleQueryMaxWords = 3;
    private const int SimpleQueryMaxLength = 30;
    private const int AiCandidateLimit = 100;
    private const int SimpleResultLimit = 20;

    public Task<SearchResult> SearchAsync(string query, CancellationToken ct = default) =>
        IsComplexQuery(query)
            ? AiSearchAsync(query, ct)
            : SimpleSearchAsync(query, ct);

    private async Task<SearchResult> SimpleSearchAsync(string query, CancellationToken ct)
    {
        var q = query.Trim();

        var prompts = await context.Prompts
            .AsNoTracking()
            .Where(p => p.IsPublic && (
                p.Name.Contains(q) ||
                p.Description.Contains(q) ||
                p.PromptTags.Any(pt => pt.Tag.Name.Contains(q))))
            .OrderByDescending(p => p.CreatedAt)
            .Take(SimpleResultLimit)
            .Include(p => p.PromptTags).ThenInclude(pt => pt.Tag)
            .Include(p => p.Likes)
            .AsSplitQuery()
            .ToListAsync(ct);

        var bundles = await context.Bundles
            .AsNoTracking()
            .Where(b =>
                (b.Name != null && b.Name.Contains(q)) ||
                (b.Description != null && b.Description.Contains(q)) ||
                b.BundleTags.Any(bt => bt.Tag.Name.Contains(q)))
            .OrderByDescending(b => b.CreatedAt)
            .Take(SimpleResultLimit)
            .Include(b => b.BundleArtifacts).ThenInclude(a => a.Prompt)
                .ThenInclude(p => p.PromptTags).ThenInclude(pt => pt.Tag)
            .Include(b => b.BundleTags).ThenInclude(bt => bt.Tag)
            .AsSplitQuery()
            .ToListAsync(ct);

        return new SearchResult(
            prompts.Select(ToPromptDto).ToList(),
            bundles.Select(ToBundleDto).ToList(),
            "simple");
    }

    private async Task<SearchResult> AiSearchAsync(string query, CancellationToken ct)
    {
        var promptSummaries = await context.Prompts
            .AsNoTracking()
            .Where(p => p.IsPublic)
            .OrderByDescending(p => p.CreatedAt)
            .Take(AiCandidateLimit)
            .Select(p => new SearchItemSummary(p.Id, p.Name, p.Description))
            .ToListAsync(ct);

        var bundleSummaries = await context.Bundles
            .AsNoTracking()
            .OrderByDescending(b => b.CreatedAt)
            .Take(AiCandidateLimit)
            .Select(b => new SearchItemSummary(b.Id, b.Name, b.Description))
            .ToListAsync(ct);

        var message = searchPromptBuilder.Build(query, promptSummaries, bundleSummaries);
        var aiResult = await aiSearchClient.SearchAsync(message, ct);

        if (aiResult.IsFailed)
            return await SimpleSearchAsync(query, ct);

        var parsed = aiResult.Value;

        var promptIds = parsed.PromptIds
            .Where(s => Guid.TryParse(s, out _))
            .Select(Guid.Parse)
            .ToList();

        var bundleIds = parsed.BundleIds
            .Where(s => Guid.TryParse(s, out _))
            .Select(Guid.Parse)
            .ToList();

        var prompts = promptIds.Count > 0
            ? await context.Prompts
                .AsNoTracking()
                .Where(p => promptIds.Contains(p.Id))
                .Include(p => p.PromptTags).ThenInclude(pt => pt.Tag)
                .Include(p => p.Likes)
                .AsSplitQuery()
                .ToListAsync(ct)
            : [];

        var bundles = bundleIds.Count > 0
            ? await context.Bundles
                .AsNoTracking()
                .Where(b => bundleIds.Contains(b.Id))
                .Include(b => b.BundleArtifacts).ThenInclude(a => a.Prompt)
                    .ThenInclude(p => p.PromptTags).ThenInclude(pt => pt.Tag)
                .Include(b => b.BundleTags).ThenInclude(bt => bt.Tag)
                .AsSplitQuery()
                .ToListAsync(ct)
            : [];

        return new SearchResult(
            prompts.Select(ToPromptDto).ToList(),
            bundles.Select(ToBundleDto).ToList(),
            "ai");
    }

    private static bool IsComplexQuery(string query)
    {
        var trimmed = query.Trim();
        var wordCount = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        return wordCount > SimpleQueryMaxWords || trimmed.Length > SimpleQueryMaxLength;
    }

    private static PromptDto ToPromptDto(PromptEntity p) =>
        new(p.Id, p.Name, p.Description, p.Content, p.AuthorId, "Unknown",
            p.IsPublic, p.Type, p.ToolTypes, p.CreatedAt, p.UpdatedAt,
            p.PromptTags.Select(pt => new TagDto(pt.Tag.Id, pt.Tag.Name)).ToList(),
            p.Likes.Count);

    private static BundleDto ToBundleDto(BundleEntity b) =>
        new(b.Id, b.Name, b.Description, b.AuthorId, "Unknown",
            b.CreatedAt, b.UpdatedAt, b.IsDynamic,
            b.ToolTypes.Count > 0 ? b.ToolTypes : null,
            b.BundleTags.Select(bt => new TagDto(bt.Tag.Id, bt.Tag.Name)).ToList(),
            b.BundleArtifacts.Select(a => new BundleArtifactDto(
                a.Prompt.Id, a.Prompt.Name, a.Prompt.Description, a.Prompt.Type,
                a.Prompt.ToolTypes.Count > 0 ? a.Prompt.ToolTypes : null,
                a.Prompt.PromptTags.Select(pt => new TagDto(pt.Tag.Id, pt.Tag.Name)).ToList()
            )).ToList());
}
