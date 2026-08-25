using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PharmaCare.Domain.Entities;
using PharmaCare.Infrastructure.Persistence;
using PharmaCare.Infrastructure.Persistence.Interceptors;
using Xunit;

namespace PharmaCare.Tests.Integration;

/// <summary>
/// Hosts the real API pipeline against a private in-memory SQLite database,
/// so tests exercise routing, validation, authentication and EF Core together.
/// </summary>
public sealed class PharmaCareApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@pharmacare.test";
    public const string AdminPassword = "Admin#12345";

    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();

        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.EnsureCreatedAsync();

        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
    }

    public new async Task DisposeAsync()
    {
        await connection.DisposeAsync();
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = "DataSource=:memory:",
                ["Jwt:Key"] = "integration-tests-signing-key-integration-tests-signing-key",
                ["Jwt:Issuer"] = "PharmaCare.Tests",
                ["Jwt:Audience"] = "PharmaCare.Tests",
                ["Database:MigrateOnStartup"] = "false",
                ["Database:SeedOnStartup"] = "false",
                ["Seed:AdminEmail"] = AdminEmail,
                ["Seed:AdminPassword"] = AdminPassword,
                ["Cors:AllowedOrigins:0"] = "http://localhost",
                ["RateLimiting:AuthenticationPermitLimit"] = "10000",
                ["RateLimiting:GlobalPermitLimit"] = "10000",
            }));

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();

            services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
            {
                options.AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
                options.UseSqlite(connection);
            });
        });
    }

    /// <summary>Signs in as the seeded administrator and returns an authenticated client.</summary>
    public async Task<HttpClient> CreateAdminClientAsync() =>
        await CreateAuthenticatedClientAsync(AdminEmail, AdminPassword);

    /// <summary>Registers a brand new customer and returns an authenticated client.</summary>
    public async Task<HttpClient> CreateCustomerClientAsync()
    {
        var email = $"customer-{Guid.NewGuid():N}@pharmacare.test";
        const string password = "Customer#12345";

        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            firstName = "Test",
            lastName = "Customer",
            email,
            password,
        });

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<TokenPayload>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", payload!.AccessToken);
        return client;
    }

    public async Task<ApplicationUser?> FindUserAsync(string email)
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Users.FirstOrDefaultAsync(user => user.Email == email);
    }

    public async Task<Guid> GetSeededProductIdAsync(int minimumStock = 1)
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var product = await context.Products.FirstAsync(entity =>
            entity.IsActive && entity.StockQuantity >= minimumStock);
        return product.Id;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<TokenPayload>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", payload!.AccessToken);
        return client;
    }

    private sealed record TokenPayload(string AccessToken, string RefreshToken);
}
