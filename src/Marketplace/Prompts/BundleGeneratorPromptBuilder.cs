using Marketplace.Models;
using Newtonsoft.Json;

namespace Marketplace.Prompts;

public interface IBundleGeneratorPromptBuilder
{
    PromptMessage Build(string userPrompt, IEnumerable<PromptSummary> availablePrompts);
}

public sealed record PromptSummary(Guid Id, string Name, string Description);

internal sealed class BundleGeneratorPromptBuilder : IBundleGeneratorPromptBuilder
{
    public PromptMessage Build(string userPrompt, IEnumerable<PromptSummary> availablePrompts)
    {
        const string systemMessage =
            """
            You are an expert curator of AI prompt collections.
            Your task is to create a "bundle" — a curated collection of AI prompts that best fits the user's intent.

            You will receive:
            1. A user request describing the purpose of the bundle.
            2. A JSON array of available prompts, each with an id, name, and description.

            Select the most relevant prompts for the user's request and provide a short bundle name and description.

            IMPORTANT RULES:
            - Your response MUST be valid JSON only.
            - Do NOT use markdown formatting or code blocks.
            - Do NOT include explanations or text outside the JSON.
            - Select between 1 and 15 prompts.
            - Only select prompts from the provided list using their exact IDs.

            JSON schema:
            {
              "name": "string",
              "description": "string",
              "selectedPromptIds": ["uuid", ...]
            }
            """;

        var promptList = availablePrompts.Select(p => new { p.Id, p.Name, p.Description });
        var userMessage =
            $"""
             User request: {userPrompt}

             Available prompts:
             {JsonConvert.SerializeObject(promptList, Formatting.Indented)}
             """;

        return new PromptMessage(systemMessage, userMessage);
    }
}
