using System.ComponentModel.DataAnnotations;

namespace Marketplace.Models;

public sealed record BundleGenerateRequest(
    [Required, MinLength(1)] string Prompt);
