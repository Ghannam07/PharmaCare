using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace PharmaCare.Tests.Integration;

public sealed class AuthEndpointsTests(PharmaCareApiFactory factory) : IClassFixture<PharmaCareApiFactory>
{
    [Fact]
    public async Task Register_CreatesCustomerAndReturnsTokens()
    {
        var client = factory.CreateClient();
        var email = $"new-{Guid.NewGuid():N}@pharmacare.test";

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            firstName = "New",
            lastName = "Customer",
            email,
            password = "Customer#12345",
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var tokens = await response.Content.ReadFromJsonAsync<AuthResponse>();
        tokens!.AccessToken.Should().NotBeNullOrWhiteSpace();
        tokens.RefreshToken.Should().NotBeNullOrWhiteSpace();
        tokens.User.Roles.Should().Contain("Customer");
        (await factory.FindUserAsync(email)).Should().NotBeNull();
    }

    [Fact]
    public async Task Register_RejectsDuplicateEmail()
    {
        var client = factory.CreateClient();
        var email = $"dupe-{Guid.NewGuid():N}@pharmacare.test";
        var payload = new { firstName = "A", lastName = "B", email, password = "Customer#12345" };

        (await client.PostAsJsonAsync("/api/v1/auth/register", payload)).EnsureSuccessStatusCode();
        var second = await client.PostAsJsonAsync("/api/v1/auth/register", payload);

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Login_WithWrongPassword_DoesNotLeakWhetherTheAccountExists()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = PharmaCareApiFactory.AdminEmail,
            password = "totally-wrong",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("Invalid email or password");
    }

    [Fact]
    public async Task Me_ReturnsProfileOfAuthenticatedUser()
    {
        var client = await factory.CreateAdminClientAsync();

        var profile = await client.GetFromJsonAsync<ProfileResponse>("/api/v1/auth/me");

        profile!.Email.Should().Be(PharmaCareApiFactory.AdminEmail);
        profile.Roles.Should().Contain("Admin");
    }

    [Fact]
    public async Task Me_RequiresAuthentication()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_RotatesTheRefreshTokenAndInvalidatesTheOldOne()
    {
        var client = factory.CreateClient();
        var email = $"refresh-{Guid.NewGuid():N}@pharmacare.test";
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            firstName = "Refresh",
            lastName = "User",
            email,
            password = "Customer#12345",
        });
        var initial = await register.Content.ReadFromJsonAsync<AuthResponse>();

        var refreshed = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = initial!.RefreshToken });
        refreshed.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotated = await refreshed.Content.ReadFromJsonAsync<AuthResponse>();
        rotated!.RefreshToken.Should().NotBe(initial.RefreshToken);

        var reuse = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = initial.RefreshToken });
        reuse.IsSuccessStatusCode.Should().BeFalse();
    }

    [Fact]
    public async Task Logout_RevokesTheRefreshToken()
    {
        var client = factory.CreateClient();
        var email = $"logout-{Guid.NewGuid():N}@pharmacare.test";
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            firstName = "Logout",
            lastName = "User",
            email,
            password = "Customer#12345",
        });
        var tokens = await register.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);

        var logout = await client.PostAsJsonAsync("/api/v1/auth/logout", new { refreshToken = tokens.RefreshToken });
        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var reuse = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = tokens.RefreshToken });
        reuse.IsSuccessStatusCode.Should().BeFalse();
    }

    private sealed record AuthResponse(
        string AccessToken,
        string RefreshToken,
        DateTimeOffset ExpiresAtUtc,
        ProfileResponse User);

    private sealed record ProfileResponse(Guid Id, string Email, IReadOnlyList<string> Roles);
}
