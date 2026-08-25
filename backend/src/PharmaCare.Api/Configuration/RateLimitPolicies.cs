using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace PharmaCare.Api;

public static class RateLimitPolicies
{
    /// <summary>Tight limit for credential and public form endpoints.</summary>
    public const string Authentication = "authentication";
}

/// <summary>Fixed-window request budgets, per authenticated user or per client IP.</summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public int AuthenticationPermitLimit { get; set; } = 10;

    public int GlobalPermitLimit { get; set; } = 120;

    public int WindowSeconds { get; set; } = 60;
}

public static class RateLimitingSetup
{
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RateLimitingOptions>(configuration.GetSection(RateLimitingOptions.SectionName));

        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(RateLimitPolicies.Authentication, context =>
                CreateLimiter(context, limits => limits.AuthenticationPermitLimit));

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                CreateLimiter(context, limits => limits.GlobalPermitLimit));
        });
    }

    private static RateLimitPartition<string> CreateLimiter(
        HttpContext context,
        Func<RateLimitingOptions, int> permitLimit)
    {
        var limits = context.RequestServices.GetRequiredService<IOptions<RateLimitingOptions>>().Value;

        return RateLimitPartition.GetFixedWindowLimiter(
            PartitionKey(context),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit(limits),
                Window = TimeSpan.FromSeconds(limits.WindowSeconds),
            });
    }

    private static string PartitionKey(HttpContext context) =>
        context.User.Identity?.IsAuthenticated == true
            ? context.User.Identity!.Name ?? "authenticated"
            : context.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
}
