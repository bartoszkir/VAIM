using Marketplace.Models;
using Marketplace.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Controllers;

/// <summary>Hybrid AI + full-text search across prompts and bundles.</summary>
[ApiController]
[Authorize]
[Route("api/search")]
[Produces("application/json")]
public sealed class SearchController(ISearchService searchService) : ControllerBase
{
    /// <summary>Searches prompts and bundles using hybrid logic.</summary>
    /// <remarks>
    /// Short queries (≤3 words or ≤30 chars) use fast database full-text search on name, description and tags.
    /// Longer descriptive queries are sent to Azure OpenAI (GPT-4o) for semantic search.
    /// Falls back to simple search if AI is unavailable.
    /// </remarks>
    /// <param name="q">Search query — can be a keyword (e.g. "UI") or a full sentence (e.g. "I want a prompt to refactor React components").</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">Matching prompts and bundles with the search mode used.</response>
    /// <response code="400">Query is empty.</response>
    [HttpGet]
    [ProducesResponseType<SearchResult>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search([FromQuery] string q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest("Query parameter 'q' is required.");

        var result = await searchService.SearchAsync(q, ct);
        return Ok(result);
    }
}
