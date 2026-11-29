using ExpenseTracker.Infrastructure.DemoData;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>
/// Creates the schema and, when enabled, the demo data when the application starts.
/// Fails fast if the database is unreachable or the demo configuration is invalid.
/// </summary>
internal sealed class DatabaseInitializationService(
    DatabaseInitializer initializer,
    IServiceScopeFactory scopeFactory) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await initializer.InitializeAsync(cancellationToken);

        // Repositories are scoped and this service is a singleton, so seeding runs inside its own scope.
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
