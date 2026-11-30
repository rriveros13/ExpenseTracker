using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace ExpenseTracker.Api.Tests.FullStack;

/// <summary>
/// Hosts the API exactly as composed for production: real repositories, real SQL, the schema created by the
/// startup initializer, password hashing and JWT. Only the database is a throwaway PostgreSQL 18 container.
/// Requires Docker. Complements the fast endpoint tests (in-memory storage) and the repository tests (SQL only).
/// </summary>
public sealed class PostgresApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18-alpine").Build();

    // Runs before the first test, so the connection string exists when the host is built.
    public async ValueTask InitializeAsync() => await _database.StartAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", _database.GetConnectionString());
        builder.UseSetting("Jwt:Issuer", "expense-tracker-full-stack-tests");
        builder.UseSetting("Jwt:Audience", "expense-tracker-full-stack-tests-clients");
        builder.UseSetting("Jwt:SigningKey", "full-stack-tests-only-signing-key-32-plus-bytes");
        builder.UseSetting("RateLimiting:Auth:PermitLimit", "1000");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}
