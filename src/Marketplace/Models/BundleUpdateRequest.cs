using System.ComponentModel.DataAnnotations;
using Marketplace.Persistence.Entities;

namespace Marketplace.Models;

public sealed record BundleUpdateRequest(
    [Required, MinLength(1), MaxLength(200)] string Name,
    [MaxLength(1000)] string Description,
    [Required, MinLength(1)] List<Guid> ArtifactIds,
    List<ToolType>? ToolTypes,
    List<Guid>? TagIds);
