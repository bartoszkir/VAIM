using System.ComponentModel.DataAnnotations;

namespace Marketplace.Models;

public sealed record BundleDownloadByArtifactIdsRequest(
    [Required, MinLength(1)] List<Guid> ArtifactIds);
