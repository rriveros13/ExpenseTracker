using System.Globalization;
using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Application.Tests.Fakes;
using ExpenseTracker.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace ExpenseTracker.Api.Tests;

/// <summary>
/// Hosts the real API in memory (routing, auth, controllers, serialization, error handling).
/// Storage is swapped for an in-memory repository: SQL behavior is covered by the Infrastructure tests.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly InMemoryUserRepository _users = new();
    private readonly InMemoryExpenseRepository _expenses = new();

    /// <summary>
    /// Login/register attempts allowed per window. High by default so the other endpoint tests, which register and
    /// log in many users from the same in-memory client, are not throttled; the rate-limit tests lower it.
    /// </summary>
    protected virtual int AuthAttemptsPerWindow => 1000;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", "Host=localhost;Database=not-used-by-api-tests");
        builder.UseSetting("Jwt:Issuer", "expense-tracker-api-tests");
        builder.UseSetting("Jwt:Audience", "expense-tracker-api-tests-clients");
        builder.UseSetting("Jwt:SigningKey", "api-tests-only-signing-key-with-32-plus-bytes");
        builder.UseSetting("Jwt:ExpirationMinutes", "60");
        builder.UseSetting("RateLimiting:Auth:PermitLimit", AuthAttemptsPerWindow.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("RateLimiting:Auth:WindowSeconds", "60");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IUserRepository>();
            services.AddSingleton<IUserRepository>(_users);
            services.RemoveAll<IExpenseRepository>();
            services.AddSingleton<IExpenseRepository>(_expenses);
            services.RemoveAll<ICategoryRepository>();
            services.AddSingleton<ICategoryRepository, InMemoryCategoryRepository>();

            // No database here, so skip the schema creation that runs on startup.
            var startupDatabaseWork = services
                .Where(descriptor => descriptor.ServiceType == typeof(IHostedService)
                    && descriptor.ImplementationType?.Assembly == typeof(DatabaseInitializer).Assembly)
                .ToList();

            foreach (var descriptor in startupDatabaseWork)
            {
                services.Remove(descriptor);
            }
        });
    }
}
