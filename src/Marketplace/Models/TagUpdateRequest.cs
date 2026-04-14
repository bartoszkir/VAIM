using System.ComponentModel.DataAnnotations;

namespace Marketplace.Models;

public sealed record TagUpdateRequest([Required, MaxLength(100)] string Name);
