using Npgsql;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>Creates the database schema. The script is idempotent, so it is safe to run on every startup.</summary>
// Red phase stub: implemented in the next commit.
#pragma warning disable CS9113
public sealed class DatabaseInitializer(NpgsqlDataSource dataSource)
#pragma warning restore CS9113
{
    public Task InitializeAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
}
