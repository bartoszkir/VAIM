using Marketplace.Models;
using Marketplace.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Controllers;

/// <summary>Multi-type ZIP download across prompts and bundles.</summary>
[ApiController]
[Authorize]
[Route("api/download")]
public sealed class DownloadController(IMultiDownloadService multiDownloadService) : ControllerBase
{
    /// <summary>Downloads a ZIP archive containing a mix of selected prompts and bundles.</summary>
    /// <remarks>
    /// Prompts are packed as <c>prompts/{name}.md</c>.
    /// Bundle artifacts are packed as <c>bundles/{bundle-name}/{artifact-name}.md</c>.
    /// </remarks>
    /// <param name="request">List of items to include, each with an ID and type (Prompt = 1, Bundle = 2).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">ZIP archive containing the requested files.</response>
    /// <response code="400">Validation failed or items list is empty.</response>
    [HttpPost]
    [Produces("application/zip", "application/octet-stream")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Download([FromBody] MultiDownloadRequest request, CancellationToken ct)
    {
        var (stream, fileName) = await multiDownloadService.DownloadAsync(request.Items, ct);
        return File(stream, "application/zip", fileName);
    }
}
