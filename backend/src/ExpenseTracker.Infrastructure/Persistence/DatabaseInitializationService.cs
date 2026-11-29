using Microsoft.Extensions.Hosting;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>Creates the schema when the application starts. Fails fast if the database is unreachable.</summary>
internal sealed class DatabaseInitializationService(DatabaseInitializer initializer) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => initializer.InitializeAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
