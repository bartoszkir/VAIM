using Marketplace.Models;

namespace Marketplace.Prompts;

public interface IPromptParserPromptBuilder
{
    PromptMessage Build(string markdownPrompt, List<string> existingTags);
}

internal class PromptParserPromptBuilder : IPromptParserPromptBuilder
{
    public PromptMessage Build(string markdownPrompt, List<string> existingTags)
    {
        var tags = string.Join(", ", existingTags);

        var systemMessage =
            """
                You are a strict markdown parser and tag classifier.

                Extract metadata from an AI skill markdown document.

                You must also match tags against the provided list of existing tags.

                If a tag already exists, return it with newTag = false.
                If it does not exist, create a new tag and set newTag = true.

                If category, model or tags are missing, infer them from the content.

                Use the closest semantic match from existing tags when possible.
                Avoid creating new tags if a similar tag already exists.

                IMPORTANT RULES:
                - Your response MUST be valid JSON.
                - Do NOT use markdown formatting.
                - Do NOT wrap the response in ``` or \"\"\".
                - Do NOT include explanations or text outside the JSON.
                - Return ONLY the JSON object.
                - The "content" field must contain the ORIGINAL markdown document exactly as provided.
                - Do NOT modify, summarize, or reformat the markdown content.
                - Escape newline characters using \\n so the JSON remains valid.

                JSON schema:
                {
                  "title": string,
                  "description": string,
                  "content": string,
                  "tags": [
                    {
                      "name": string,
                      "newTag": boolean
                    }
                  ],
                  "category": string | null,
                  "model": string | null
                }
            """;

        var userMessage =
            $"""
             Existing tags in database:

             {tags}

             Extract metadata from this markdown AI skill.

             Markdown:

             {markdownPrompt}
             """;

        return new PromptMessage(systemMessage, userMessage);
    }
}