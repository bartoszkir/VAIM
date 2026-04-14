using Marketplace.Persistence.Entities;

namespace Marketplace.Models;

public sealed record PromptDto(
    Guid Id,
    string Name,
    string Description,
    string Content,
    Guid AuthorId,
    string AuthorDisplayName,
    bool IsPublic,
    PromptType Type,
    IReadOnlyList<ToolType> ToolTypes,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<TagDto> Tags,
    int LikesCount);
