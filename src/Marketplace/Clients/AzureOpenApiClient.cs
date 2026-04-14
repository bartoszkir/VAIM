using Azure;
using Marketplace.Configurations;
using Marketplace.Models;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Azure.AI.OpenAI;
using FluentResults;
using OpenAI.Chat;

namespace Marketplace.Clients;

public interface IPromptParserClient
{
    Task<Result<ParsedPromptDto>> ParseAsync(PromptMessage promptMessage, CancellationToken cancellationToken);
}

internal sealed class AzurePromptParserClient : IPromptParserClient
{
    private readonly OpenApiConfiguration _openApiConfiguration;

    public AzurePromptParserClient(IOptions<OpenApiConfiguration> openApiConfiguration)
    {
        _openApiConfiguration = openApiConfiguration.Value;
    }

    public async Task<Result<ParsedPromptDto>> ParseAsync(PromptMessage promptMessage, CancellationToken cancellationToken)
    {
        try
        {
            var azureClient = new AzureOpenAIClient(new Uri(_openApiConfiguration.Endpoint!),
                                                    new AzureKeyCredential(_openApiConfiguration.ApiKey!));

            var client = azureClient.GetChatClient(_openApiConfiguration.Deployment);

            var chatCompletionOptions = new ChatCompletionOptions
            {
                MaxOutputTokenCount = 4096,
                Temperature = 0,
                TopP = 1.0f
            };

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(promptMessage.SystemMessage),
                new UserChatMessage(promptMessage.UserMessage)
            };

            var result = await client.CompleteChatAsync(messages, chatCompletionOptions, cancellationToken: cancellationToken);
            var parsedPromptDto = JsonConvert.DeserializeObject<ParsedPromptDto>(result.Value.Content[0].Text);
            return Result.Ok(parsedPromptDto!);
        }
        catch (Exception e)
        {
            return Result.Fail<ParsedPromptDto>($"Prompt parsing failed. Error: {e}");
        }
    }
}
