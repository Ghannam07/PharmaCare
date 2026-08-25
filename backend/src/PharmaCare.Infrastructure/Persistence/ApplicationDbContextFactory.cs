using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PharmaCare.Infrastructure.Persistence;

/// <summary>
/// Used by <c>dotnet ef</c> only. The connection string is never opened while scaffolding
/// migrations, so a placeholder is enough; set <c>PHARMACARE_CONNECTION</c> to override it.
/// </summary>
public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("PHARMACARE_CONNECTION")
            ?? "Server=localhost,1433;Database=PharmaCare;User Id=sa;Password=placeholder;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }
}
