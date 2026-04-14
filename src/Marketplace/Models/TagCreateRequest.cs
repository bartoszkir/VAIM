using System.ComponentModel.DataAnnotations;

namespace Marketplace.Models;

public sealed record TagCreateRequest([Required, MaxLength(100)] string Name);
