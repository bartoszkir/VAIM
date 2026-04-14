using Marketplace.Models;
using Marketplace.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Controllers;

/// <summary>Manages tags used to categorise prompts.</summary>
[ApiController]
[Authorize]
[Route("api/tags")]
[Produces("application/json")]
public sealed class TagController(ITagService tagService) : ControllerBase
{
    /// <summary>Returns all tags ordered alphabetically.</summary>
    /// <response code="200">List of all tags.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TagDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var tags = await tagService.GetAllAsync(ct);
        return Ok(tags);
    }

    /// <summary>Creates a new tag.</summary>
    /// <param name="request">Tag name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="201">Tag created. Location header points to the new resource.</response>
    /// <response code="400">Validation failed.</response>
    [HttpPost]
    [ProducesResponseType<TagDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] TagCreateRequest request, CancellationToken ct)
    {
        var tag = await tagService.CreateAsync(request, ct);
        return Created($"/api/tags/{tag.Id}", tag);
    }

    /// <summary>Updates the name of an existing tag.</summary>
    /// <param name="id">The tag GUID.</param>
    /// <param name="request">New tag name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">Updated tag.</response>
    /// <response code="404">Tag not found.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<TagDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] TagUpdateRequest request, CancellationToken ct)
    {
        var tag = await tagService.UpdateAsync(id, request, ct);
        return Ok(tag);
    }

    /// <summary>Deletes a tag.</summary>
    /// <param name="id">The tag GUID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="204">Tag deleted successfully.</response>
    /// <response code="404">Tag not found.</response>
    /// <response code="409">Tag is still assigned to one or more prompts and cannot be deleted.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await tagService.DeleteAsync(id, ct);
        return NoContent();
    }
}
