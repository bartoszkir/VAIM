using System.ComponentModel.DataAnnotations;
using Marketplace.Persistence.Entities;

namespace Marketplace.Models;

public sealed record PromptUpdateRequest(
    [Required, MaxLength(200)] string Name,
    [Required, MaxLength(1000)] string Description,
    [Required] string Content,
    [Required] PromptType Type,
    [Required] List<ToolType> ToolTypes,
    List<Guid>? TagIds,
    bool IsPublic);
