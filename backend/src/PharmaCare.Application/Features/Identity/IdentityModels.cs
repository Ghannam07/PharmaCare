namespace PharmaCare.Application.Features.Identity;

public sealed record RegisterRequest(
    string FirstName,
    string LastName,
    string Email,
    string Password,
    string? PhoneNumber);

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record AuthenticationResultDto(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAtUtc,
    UserProfileDto User);

public sealed record UserProfileDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    IReadOnlyList<string> Roles);

public interface IIdentityService
{
    Task<AuthenticationResultDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    Task<AuthenticationResultDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    Task<AuthenticationResultDto> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);

    Task RevokeRefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);

    Task<UserProfileDto> GetCurrentProfileAsync(CancellationToken cancellationToken = default);

    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
}
