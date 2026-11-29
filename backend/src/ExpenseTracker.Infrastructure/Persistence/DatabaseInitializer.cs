using Npgsql;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>Creates the database schema. The script is idempotent, so it is safe to run on every startup.</summary>
public sealed class DatabaseInitializer(NpgsqlDataSource dataSource)
{
    private const string SchemaScript = "ExpenseTracker.Infrastructure.Persistence.Scripts.schema.sql";

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var sql = await ReadEmbeddedScriptAsync(SchemaScript, cancellationToken);

        await using var command = dataSource.CreateCommand(sql);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<string> ReadEmbeddedScriptAsync(string resourceName, CancellationToken cancellationToken)
    {
        await using var stream = typeof(DatabaseInitializer).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded SQL script '{resourceName}' was not found.");

        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
