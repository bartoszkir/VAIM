using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using UserIdentity.Configurations;
using Veracity.Services.Api;

namespace UserIdentity.Controllers;

/// <summary>Handles authentication flows via Veracity OpenID Connect.</summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthorizationController : ControllerBase
{
    private readonly IMy _my;
    private readonly VeracityConfiguration _veracityConfig;

    public AuthorizationController(IMy my, IOptions<VeracityConfiguration> veracityConfig)
    {
        _my = my;
        _veracityConfig = veracityConfig.Value;
    }

    /// <summary>Signs the authenticated user out and redirects to the configured post-logout URI.</summary>
    /// <remarks>Clears both the cookie and the OpenID Connect session. Requires an active session.</remarks>
    /// <response code="302">Redirect to the post-logout URI.</response>
    [Authorize]
    [HttpGet("SignOut")]
    [ProducesResponseType(StatusCodes.Status302Found)]
    public new IActionResult SignOut()
    {
        return SignOut(new AuthenticationProperties
                       {
                           RedirectUri = _veracityConfig.RedirectUri
                       }, CookieAuthenticationDefaults.AuthenticationScheme,
                       OpenIdConnectDefaults.AuthenticationScheme);
    }

    /// <summary>Initiates the Veracity OpenID Connect login flow.</summary>
    /// <remarks>Redirects the browser to the Veracity identity provider. After successful login the user is redirected back to the configured redirect URI.</remarks>
    /// <response code="302">Redirect to the Veracity identity provider login page.</response>
    [HttpGet("SignIn")]
    [ProducesResponseType(StatusCodes.Status302Found)]
    public IActionResult SignIn()
    {
        return Challenge(new AuthenticationProperties
        {
            RedirectUri = _veracityConfig.RedirectUri
        }, OpenIdConnectDefaults.AuthenticationScheme);
    }

    /// <summary>Returns the Veracity profile of the currently authenticated user and subscribes them to the service.</summary>
    /// <response code="200">User profile from the Veracity platform.</response>
    /// <response code="401">No active session or the Veracity token is invalid/expired.</response>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MeAsync(CancellationToken ct)
    {
        try
        {
            var userInfo = await _my.Info();
            return Ok(userInfo);
        }
        catch (Exception)
        {
            return Unauthorized();
        }
    }
}
