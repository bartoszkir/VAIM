namespace Marketplace.Models;

public sealed record SearchResult(
    IReadOnlyList<PromptDto> Prompts,
    IReadOnlyList<BundleDto> Bundles,
    string SearchMode); // "simple" | "ai"
