using FluentResults;
using Marketplace.Models;

namespace Marketplace.Clients;

public interface IAiSearchClient
{
    Task<Result<ParsedAiSearchResultDto>> SearchAsync(PromptMessage message, CancellationToken ct = default);
}
