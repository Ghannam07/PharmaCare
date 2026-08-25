using System.Security.Claims;
using PharmaCare.Application.Common.Interfaces;
using PharmaCare.Domain.Exceptions;

namespace PharmaCare.Api.Services;

/// <summary>
/// Reads the caller's identity from the JWT attached to the current HTTP request.
/// </summary>
public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public string? Email => Principal?.FindFirstValue(ClaimTypes.Email);

    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsInRole(string role) => Principal?.IsInRole(role) ?? false;

    public Guid RequireUserId() =>
        UserId ?? throw new ForbiddenException("This operation requires an authenticated user.");
}
