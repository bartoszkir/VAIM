using Marketplace.Extensions;
using Marketplace.Models;
using Marketplace.Persistence.Entities;
using Marketplace.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Controllers;

/// <summary>Manages curated AI prompt bundles.</summary>
[ApiController]
[Authorize]
[Route("api/bundles")]
[Produces("application/json")]
public sealed class BundleController(IBundleService bundleService) : ControllerBase
{
    /// <summary>Returns a paginated list of bundles.</summary>
    /// <param name="page">Page number, starting at 1.</param>
    /// <param name="pageSize">Number of items per page (1–100).</param>
    /// <param name="search">Optional full-text search on name and description.</param>
    /// <param name="toolType">Optional tool type filter.</param>
    /// <param name="tagIds">Optional tag IDs — returns bundles tagged with any of the specified tags.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">Paged result of bundles.</response>
    /// <response code="400">Invalid pagination parameters.</response>
    [HttpGet("paging")]
    [ProducesResponseType<PagedResult<BundleDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetPaging(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        [FromQuery] string? search = null,
        [FromQuery] ToolType? toolType = null,
        [FromQuery] List<Guid>? tagIds = null,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
            return BadRequest("Invalid pagination parameters. Page must be >= 1 and pageSize must be between 1 and 100.");

        var result = await bundleService.GetPagedAsync(page, pageSize, search, toolType, tagIds, ct);
        return Ok(result);
    }

    /// <summary>Returns a single bundle by its identifier.</summary>
    /// <param name="id">The bundle GUID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">Bundle details including artifacts and tags.</response>
    /// <response code="404">Bundle not found.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<BundleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var bundle = await bundleService.GetByIdAsync(id, ct);
        return bundle is null ? NotFound() : Ok(bundle);
    }

    /// <summary>Creates a new static bundle manually.</summary>
    /// <param name="request">Bundle data including name, description and artifact IDs.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">Bundle created successfully.</response>
    /// <response code="400">Validation failed.</response>
    [HttpPost("create")]
    [ProducesResponseType<BundleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] BundleCreateRequest request, CancellationToken ct)
    {
        var user = HttpContext.User.Identity!.AuthenticatedUser();
        var bundle = await bundleService.CreateAsync(request, user.VeracityUserId, ct);
        return Ok(bundle);
    }

    /// <summary>Updates an existing static bundle.</summary>
    /// <param name="id">The bundle GUID.</param>
    /// <param name="request">Updated fields: name, description, artifacts and tags.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">Updated bundle.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="404">Bundle not found.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<BundleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] BundleUpdateRequest request, CancellationToken ct)
    {
        var bundle = await bundleService.UpdateAsync(id, request, ct);
        return Ok(bundle);
    }

    /// <summary>Generates a dynamic bundle from a natural language prompt using AI.</summary>
    /// <param name="request">User prompt describing the desired bundle.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">AI-generated bundle.</response>
    /// <response code="400">Prompt could not be processed by the LLM.</response>
    [HttpPost("generate")]
    [ProducesResponseType<BundleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Generate([FromBody] BundleGenerateRequest request, CancellationToken ct)
    {
        var user = HttpContext.User.Identity!.AuthenticatedUser();
        var bundle = await bundleService.GenerateAsync(request, user.VeracityUserId, ct);
        return Ok(bundle);
    }

    /// <summary>Downloads a bundle as a ZIP archive by bundle ID.</summary>
    /// <param name="id">The bundle GUID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">ZIP stream containing all artifact markdown files.</response>
    /// <response code="404">Bundle not found.</response>
    [HttpGet("{id:guid}/download")]
    [Produces("application/zip", "application/octet-stream")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var (stream, fileName) = await bundleService.DownloadAsync(id, ct);
        return File(stream, "application/zip", fileName);
    }

    /// <summary>Downloads a ZIP archive built from explicit artifact IDs.</summary>
    /// <param name="request">List of artifact (prompt) IDs to include in the ZIP.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">ZIP stream containing the requested artifact markdown files.</response>
    /// <response code="400">Validation failed.</response>
    [HttpPost("download")]
    [Produces("application/zip", "application/octet-stream")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DownloadByArtifactIds([FromBody] BundleDownloadByArtifactIdsRequest request, CancellationToken ct)
    {
        var (stream, fileName) = await bundleService.DownloadByArtifactIdsAsync(request.ArtifactIds, ct);
        return File(stream, "application/zip", fileName);
    }
}
