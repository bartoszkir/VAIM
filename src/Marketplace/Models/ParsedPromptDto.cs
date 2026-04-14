namespace Marketplace.Models;

public sealed record ParsedPromptDto
{
    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string Content { get; set; } = null!;

    public List<ParsedTagDto> Tags { get; set; } = new();

    public string? Category { get; set; }

    public string? Model { get; set; }
}