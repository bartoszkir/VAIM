using Marketplace.Extensions;
using Marketplace.Models;
using Marketplace.Persistence.Entities;
using Marketplace.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using Microsoft.AspNetCore.Authorization;

namespace Marketplace.Controllers;

/// <summary>Manages AI prompts in the marketplace.</summary>
[ApiController]
[Authorize]
[Route("api/prompts")]
[Produces("application/json")]
public sealed class PromptController(IPromptService promptService) : ControllerBase
{
    /// <summary>Returns all available prompt types (Agent, Instruction, Skill, Prompt).</summary>
    /// <response code="200">List of prompt types with numeric id and name.</response>
    [HttpGet("types")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetAllTypes()
    {
        var types = Enum.GetValues<PromptType>()
            .Select(t => new { id = (int)t, name = t.ToString() });

        return Ok(types);
    }

    /// <summary>Returns all available tool types (Copilot, Claude).</summary>
    /// <response code="200">List of tool types with numeric id and name.</response>
    [HttpGet("toolTypes")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetAllToolTypes()
    {
        var types = Enum.GetValues<ToolType>()
                        .Select(t => new { id = (int)t, name = t.ToString() });

        return Ok(types);
    }

    /// <summary>Returns all public prompts ordered by newest first.</summary>
    /// <param name="type">Optional prompt type filter.</param>
    /// <param name="toolType">Optional tool type filter — returns prompts that support this tool.</param>
    /// <param name="tagIds">Optional tag IDs — returns prompts tagged with any of the specified tags.</param>
    /// <response code="200">List of public prompts including tags and like count.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PromptDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] PromptType? type,
        [FromQuery] ToolType? toolType,
        [FromQuery] List<Guid>? tagIds,
        CancellationToken ct)
    {
        var prompts = await promptService.GetAllAsync(type, toolType, tagIds, ct);
        return Ok(prompts);
    }

    /// <summary>Returns a paginated list of public prompts.</summary>
    /// <param name="page">Page number, starting at 1.</param>
    /// <param name="pageSize">Number of items per page (1–100).</param>
    /// <param name="type">Optional prompt type filter.</param>
    /// <param name="toolType">Optional tool type filter — returns prompts that support this tool.</param>
    /// <param name="tagIds">Optional tag IDs — returns prompts tagged with any of the specified tags.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">Paged result including items, total count, page and page size.</response>
    /// <response code="400">Invalid pagination parameters.</response>
    [HttpGet("paging")]
    [ProducesResponseType<PagedResult<PromptDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetPaging(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] PromptType? type = null,
        [FromQuery] ToolType? toolType = null,
        [FromQuery] List<Guid>? tagIds = null,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
            return BadRequest("Invalid pagination parameters. Page must be >= 1 and pageSize must be between 1 and 100.");

        var result = await promptService.GetPagedAsync(page, pageSize, type, toolType, tagIds, ct);
        return Ok(result);
    }

    /// <summary>Returns a single prompt by its identifier.</summary>
    /// <param name="id">The prompt GUID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">Prompt details including tags and like count.</response>
    /// <response code="404">Prompt not found.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<PromptDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var prompt = await promptService.GetByIdAsync(id, ct);
        return prompt is null ? NotFound() : Ok(prompt);
    }

    /// <summary>Downloads the prompt content as a Markdown file.</summary>
    /// <param name="id">The prompt GUID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">Markdown file containing the prompt content.</response>
    /// <response code="404">Prompt not found.</response>
    [HttpGet("{id:guid}/download")]
    [Produces("text/markdown")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var prompt = await promptService.GetByIdAsync(id, ct);
        if (prompt is null) return NotFound();

        var safeName = string.Concat(prompt.Name.Split(Path.GetInvalidFileNameChars()));
        var fileName = $"{safeName}.md";
        var bytes = Encoding.UTF8.GetBytes(prompt.Content);

        return File(bytes, "text/markdown", fileName);
    }

    /// <summary>Creates a new prompt manually.</summary>
    /// <param name="request">Prompt data including name, description, content, type and optional tag IDs.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="201">Prompt created successfully. Location header points to the new resource.</response>
    /// <response code="400">Validation failed.</response>
    [HttpPost]
    [Route("create")]
    [ProducesResponseType<PromptDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] PromptCreateRequest request, CancellationToken ct)
    {
        var user = HttpContext.User.Identity!.AuthenticatedUser();

        var prompt = await promptService.CreateAsync(request, user.VeracityUserId, ct);
        return CreatedAtAction(nameof(GetById), new { id = prompt.Id }, prompt);
    }

    /// <summary>Creates a new prompt from raw markdown text using AI parsing.</summary>
    /// <remarks>
    /// The markdown is sent to an LLM which extracts the title, description, content and tags automatically.
    /// Existing tags are matched by name; unrecognised tags are created.
    /// </remarks>
    /// <param name="request">Markdown text and desired prompt type.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="201">Prompt created successfully.</response>
    /// <response code="400">Markdown could not be parsed by the LLM.</response>
    [HttpPost]
    [Route("create/markdown")]
    [ProducesResponseType<PromptDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateFromMarkdown([FromBody] PromptCreateFromMarkdownRequest request, CancellationToken ct)
    {
        var user = HttpContext.User.Identity!.AuthenticatedUser();

        var prompt = await promptService.CreateWithPromptAsync(request, user.VeracityUserId, ct);
        return CreatedAtAction(nameof(GetById), new { id = prompt.Id }, prompt);
    }

    /// <summary>Updates an existing prompt.</summary>
    /// <param name="id">The prompt GUID.</param>
    /// <param name="request">Updated fields: name, description, content, type, tags and visibility.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">Updated prompt.</response>
    /// <response code="404">Prompt not found.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<PromptDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] PromptUpdateRequest request, CancellationToken ct)
    {
        var prompt = await promptService.UpdateAsync(id, request, ct);
        return Ok(prompt);
    }

    /// <summary>Adds a like to a prompt on behalf of the authenticated user.</summary>
    /// <param name="id">The prompt GUID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="204">Like added successfully.</response>
    /// <response code="404">Prompt not found.</response>
    /// <response code="409">User has already liked this prompt.</response>
    [HttpPost("{id:guid}/like")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddLike(Guid id, CancellationToken ct)
    {
        var user = HttpContext.User.Identity!.AuthenticatedUser();
        await promptService.AddLikeAsync(id, user.VeracityUserId, ct);
        return NoContent();
    }

    /// <summary>Removes a like from a prompt on behalf of the authenticated user.</summary>
    /// <param name="id">The prompt GUID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="204">Like removed successfully.</response>
    /// <response code="404">Like not found for this prompt.</response>
    [HttpDelete("{id:guid}/like")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveLike(Guid id, CancellationToken ct)
    {
        var user = HttpContext.User.Identity!.AuthenticatedUser();
        await promptService.RemoveLikeAsync(id, user.VeracityUserId, ct);
        return NoContent();
    }

    /// <summary>Returns the IDs of all prompts liked by the authenticated user.</summary>
    /// <remarks>Intended to be fetched once on app load and cached client-side for O(1) liked-state lookup per prompt.</remarks>
    /// <response code="200">List of liked prompt GUIDs.</response>
    [HttpGet("my-likes")]
    [ProducesResponseType<IReadOnlyList<Guid>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyLikes(CancellationToken ct)
    {
        var user = HttpContext.User.Identity!.AuthenticatedUser();
        var likedIds = await promptService.GetMyLikedPromptIdsAsync(user.VeracityUserId, ct);
        return Ok(likedIds);
    }
}
