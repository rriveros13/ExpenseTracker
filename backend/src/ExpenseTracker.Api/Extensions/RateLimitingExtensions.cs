using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ExpenseTracker.Api.Extensions;

internal static class RateLimitingExtensions
{
    /// <summary>Policy for the public login and registration endpoints.</summary>
    public const string AuthPolicy = "auth";

    /// <summary>
    /// Brute-force protection: a fixed window of attempts per client IP, shared by login and registration
    /// (login is also costly: every attempt runs PBKDF2). Rejected requests get 429 with Retry-After.
    /// </summary>
    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(AuthRateLimitSettings.SectionName).Get<AuthRateLimitSettings>()
            ?? new AuthRateLimitSettings();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(AuthPolicy, httpContext => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = settings.PermitLimit,
                    Window = TimeSpan.FromSeconds(settings.WindowSeconds),
                    QueueLimit = 0,
                }));

            options.OnRejected = async (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                var problemDetails = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
                await problemDetails.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Too Many Requests",
                        Detail = "Too many attempts. Please wait a minute and try again.",
                        Extensions = { ["code"] = "auth.too_many_attempts" },
                    },
                });
            };
        });

        return services;
    }

    private sealed class AuthRateLimitSettings
    {
        public const string SectionName = "RateLimiting:Auth";

        public int PermitLimit { get; set; } = 10;

        public int WindowSeconds { get; set; } = 60;
    }
}
