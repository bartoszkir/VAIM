using Marketplace.Models;
using Newtonsoft.Json;

namespace Marketplace.Prompts;

public interface ISearchPromptBuilder
{
    PromptMessage Build(string query, IEnumerable<SearchItemSummary> prompts, IEnumerable<SearchItemSummary> bundles);
}

public sealed record SearchItemSummary(Guid Id, string? Name, string? Description);

internal sealed class SearchPromptBuilder : ISearchPromptBuilder
{
    public PromptMessage Build(string query, IEnumerable<SearchItemSummary> prompts, IEnumerable<SearchItemSummary> bundles)
    {
        const string systemMessage =
            """
            You are a semantic search engine for an AI prompt marketplace.
            Given a user query, identify the most relevant prompts and bundles from the provided lists.

            Return ONLY the IDs of items that are relevant to the user's intent.

            IMPORTANT RULES:
            - Your response MUST be valid JSON only, no markdown, no extra text.
            - Only return IDs that exist in the provided lists.
            - Return empty arrays if nothing is relevant.

            JSON schema:
            {
              "promptIds": ["uuid", ...],
              "bundleIds": ["uuid", ...]
            }
            """;

        var promptList = prompts.Select(p => new { id = p.Id, name = p.Name, description = p.Description });
        var bundleList = bundles.Select(b => new { id = b.Id, name = b.Name, description = b.Description });

        var userMessage =
            $"""
             User query: {query}

             Available prompts:
             {JsonConvert.SerializeObject(promptList, Formatting.Indented)}

             Available bundles:
             {JsonConvert.SerializeObject(bundleList, Formatting.Indented)}
             """;

        return new PromptMessage(systemMessage, userMessage);
    }
}
