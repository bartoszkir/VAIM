using FluentResults;
using Marketplace.Models;

namespace Marketplace.Clients;

public interface IBundleGeneratorClient
{
    Task<Result<ParsedBundleDto>> GenerateAsync(PromptMessage message, CancellationToken ct = default);
}
