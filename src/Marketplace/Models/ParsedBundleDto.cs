using Newtonsoft.Json;

namespace Marketplace.Models;

public sealed record ParsedBundleDto
{
    [JsonProperty("name")]
    public string Name { get; init; } = null!;

    [JsonProperty("description")]
    public string Description { get; init; } = null!;

    [JsonProperty("selectedPromptIds")]
    public List<string> SelectedPromptIds { get; init; } = [];
}
