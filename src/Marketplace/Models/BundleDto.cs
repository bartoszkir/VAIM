using Marketplace.Persistence.Entities;

namespace Marketplace.Models;

public sealed record BundleDto(
    Guid Id,
    string? Name,
    string? Description,
    Guid AuthorId,
    string? AuthorDisplayName,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    bool IsDynamic,
    IReadOnlyList<ToolType>? ToolTypes,
    IReadOnlyList<TagDto>? Tags,
    IReadOnlyList<BundleArtifactDto>? Artifacts);
