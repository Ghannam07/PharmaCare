using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmaCare.Application.Common.Interfaces;
using PharmaCare.Application.Features.Identity;
using PharmaCare.Domain.Constants;
using PharmaCare.Domain.Entities;
using PharmaCare.Domain.Exceptions;
using PharmaCare.Infrastructure.Persistence;

namespace PharmaCare.Infrastructure.Identity;

public sealed class IdentityService(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext context,
    IJwtTokenService tokenService,
    ICurrentUser currentUser,
    IDateTimeProvider clock) : IIdentityService
{
    public async Task<AuthenticationResultDto> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            throw new ConflictException($"An account already exists for '{email}'.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = request.PhoneNumber,
            CreatedAtUtc = clock.UtcNow,
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            throw new BusinessRuleException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }

        await userManager.AddToRoleAsync(user, Roles.Customer);

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthenticationResultDto> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());

        // Same message for unknown accounts and wrong passwords, to avoid user enumeration.
        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
        {
            throw new ForbiddenException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException("This account has been deactivated.");
        }

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthenticationResultDto> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        var hash = tokenService.HashRefreshToken(request.RefreshToken);

        var storedToken = await context.RefreshTokens
            .Include(token => token.User)
            .FirstOrDefaultAsync(token => token.TokenHash == hash, cancellationToken)
            ?? throw new ForbiddenException("Invalid refresh token.");

        if (!storedToken.IsActive(clock.UtcNow) || storedToken.User is null)
        {
            throw new ForbiddenException("Refresh token is expired or revoked.");
        }

        // Rotate: the presented token is retired as soon as a new pair is issued.
        storedToken.RevokedAtUtc = clock.UtcNow;

        return await IssueTokensAsync(storedToken.User, cancellationToken);
    }

    public async Task RevokeRefreshTokenAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        var hash = tokenService.HashRefreshToken(request.RefreshToken);

        var storedToken = await context.RefreshTokens
            .FirstOrDefaultAsync(token => token.TokenHash == hash, cancellationToken);

        if (storedToken is null || storedToken.RevokedAtUtc is not null)
        {
            return;
        }

        storedToken.RevokedAtUtc = clock.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserProfileDto> GetCurrentProfileAsync(CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        var user = await userManager.Users.FirstOrDefaultAsync(entity => entity.Id == userId, cancellationToken)
            ?? throw new NotFoundException(nameof(ApplicationUser), userId);

        var roles = await userManager.GetRolesAsync(user);

        return ToProfile(user, roles);
    }

    public async Task ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        var user = await userManager.Users.FirstOrDefaultAsync(entity => entity.Id == userId, cancellationToken)
            ?? throw new NotFoundException(nameof(ApplicationUser), userId);

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            throw new BusinessRuleException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }

    private static UserProfileDto ToProfile(ApplicationUser user, IEnumerable<string> roles) => new(
        user.Id,
        user.FirstName,
        user.LastName,
        user.Email ?? string.Empty,
        user.PhoneNumber,
        roles.ToList());

    private async Task<AuthenticationResultDto> IssueTokensAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        var roles = await userManager.GetRolesAsync(user);
        var (accessToken, expiresAt) = tokenService.CreateAccessToken(user, roles);
        var (refreshToken, refreshHash, refreshExpiresAt) = tokenService.CreateRefreshToken();

        context.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            CreatedAtUtc = clock.UtcNow,
            ExpiresAtUtc = refreshExpiresAt,
        });

        await context.SaveChangesAsync(cancellationToken);

        return new AuthenticationResultDto(accessToken, refreshToken, expiresAt, ToProfile(user, roles));
    }
}
