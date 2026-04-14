using Azure;
using Azure.AI.OpenAI;
using FluentResults;
using Marketplace.Configurations;
using Marketplace.Models;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using OpenAI.Chat;

namespace Marketplace.Clients;

internal sealed class AzureBundleGeneratorClient(IOptions<OpenApiConfiguration> config) : IBundleGeneratorClient
{
    public async Task<Result<ParsedBundleDto>> GenerateAsync(PromptMessage message, CancellationToken ct = default)
    {
        try
        {
            var azureClient = new AzureOpenAIClient(new Uri(config.Value.Endpoint!),
                                                    new AzureKeyCredential(config.Value.ApiKey!));

            var chatClient = azureClient.GetChatClient(config.Value.Deployment);

            var options = new ChatCompletionOptions
            {
                MaxOutputTokenCount = 2048,
                Temperature = 0,
                TopP = 1.0f
            };

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(message.SystemMessage),
                new UserChatMessage(message.UserMessage)
            };

            var result = await chatClient.CompleteChatAsync(messages, options, cancellationToken: ct);
            var parsed = JsonConvert.DeserializeObject<ParsedBundleDto>(result.Value.Content[0].Text);
            return Result.Ok(parsed!);
        }
        catch (Exception ex)
        {
            return Result.Fail<ParsedBundleDto>($"Bundle generation failed: {ex.Message}");
        }
    }
}
