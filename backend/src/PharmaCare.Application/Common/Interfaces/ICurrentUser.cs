namespace PharmaCare.Application.Common.Interfaces;

/// <summary>
/// Ambient information about the caller of the current request.
/// </summary>
public interface ICurrentUser
{
    Guid? UserId { get; }

    string? Email { get; }

    bool IsInRole(string role);

    /// <summary>The authenticated user id, or throws when the request is anonymous.</summary>
    Guid RequireUserId();
}
