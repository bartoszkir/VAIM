using Marketplace.Persistence.Entities;

namespace Marketplace.Models;

public sealed record BundleArtifactDto(
    Guid Id,
    string? Name,
    string? Description,
    PromptType Type,
    IReadOnlyList<ToolType>? ToolTypes,
    IReadOnlyList<TagDto>? Tags);
