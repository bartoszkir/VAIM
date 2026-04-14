using Newtonsoft.Json;

namespace Marketplace.Models;

public sealed record ParsedAiSearchResultDto
{
    [JsonProperty("promptIds")]
    public List<string> PromptIds { get; init; } = [];

    [JsonProperty("bundleIds")]
    public List<string> BundleIds { get; init; } = [];
}
