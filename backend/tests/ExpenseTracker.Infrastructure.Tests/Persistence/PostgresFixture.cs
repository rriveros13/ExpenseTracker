using ExpenseTracker.Infrastructure.Persistence;
using Npgsql;
using Testcontainers.PostgreSql;

namespace ExpenseTracker.Infrastructure.Tests.Persistence;

/// <summary>
/// Starts a real PostgreSQL 18 container once for every test in <see cref="PostgresCollection"/>
/// and creates the schema with the same initializer the application uses. Requires Docker.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public NpgsqlDataSource DataSource { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        DataSource = NpgsqlDataSource.Create(_container.GetConnectionString());
        await new DatabaseInitializer(DataSource).InitializeAsync(CancellationToken.None);
    }

    /// <summary>
    /// Creates a brand-new database (with schema) in the same container, for tests that need an empty,
    /// isolated database instead of the shared one. The caller disposes the returned data source.
    /// </summary>
    public async Task<NpgsqlDataSource> CreateIsolatedDatabaseAsync()
    {
        // Generated name (not user input), so composing it into the statement is safe.
        var name = $"isolated_{Guid.NewGuid():N}";
        await using (var command = DataSource.CreateCommand($"CREATE DATABASE {name}"))
        {
            await command.ExecuteNonQueryAsync();
        }

        var connectionString = new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = name };
        var isolated = NpgsqlDataSource.Create(connectionString.ConnectionString);
        await new DatabaseInitializer(isolated).InitializeAsync(CancellationToken.None);
        return isolated;
    }

    public async ValueTask DisposeAsync()
    {
        if (DataSource is not null)
        {
            await DataSource.DisposeAsync();
        }

        await _container.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}
