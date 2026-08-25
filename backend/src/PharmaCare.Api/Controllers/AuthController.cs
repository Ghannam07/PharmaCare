using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PharmaCare.Application.Features.Identity;

namespace PharmaCare.Api.Controllers;

/// <summary>Registration, login and token lifecycle.</summary>
[ApiVersion("1.0")]
[EnableRateLimiting(RateLimitPolicies.Authentication)]
public sealed class AuthController(IIdentityService identityService) : ApiControllerBase
{
    /// <summary>Creates a customer account and returns an initial token pair.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthenticationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthenticationResultDto>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken) =>
        Ok(await identityService.RegisterAsync(request, cancellationToken));

    /// <summary>Exchanges credentials for an access token and a refresh token.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthenticationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuthenticationResultDto>> Login(
        LoginRequest request,
        CancellationToken cancellationToken) =>
        Ok(await identityService.LoginAsync(request, cancellationToken));

    /// <summary>Rotates a refresh token and issues a new access token.</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthenticationResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthenticationResultDto>> Refresh(
        RefreshTokenRequest request,
        CancellationToken cancellationToken) =>
        Ok(await identityService.RefreshAsync(request, cancellationToken));

    /// <summary>Revokes a refresh token (logout).</summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        await identityService.RevokeRefreshTokenAsync(request, cancellationToken);
        return NoContent();
    }

    /// <summary>Returns the authenticated user's profile and roles.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserProfileDto>> Me(CancellationToken cancellationToken) =>
        Ok(await identityService.GetCurrentProfileAsync(cancellationToken));

    /// <summary>Changes the authenticated user's password.</summary>
    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        await identityService.ChangePasswordAsync(request, cancellationToken);
        return NoContent();
    }
}
