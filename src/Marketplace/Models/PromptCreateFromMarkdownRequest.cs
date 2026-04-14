using System.ComponentModel.DataAnnotations;
using Marketplace.Persistence.Entities;

namespace Marketplace.Models;

public sealed record PromptCreateFromMarkdownRequest(
    [Required] string MarkdownText,
    [Required] PromptType Type,
    [Required] List<ToolType> ToolTypes);
