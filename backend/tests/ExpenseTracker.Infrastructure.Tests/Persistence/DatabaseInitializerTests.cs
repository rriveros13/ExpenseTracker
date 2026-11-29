using ExpenseTracker.Infrastructure.Persistence;

namespace ExpenseTracker.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public class DatabaseInitializerTests(PostgresFixture database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task InitializeAsync_CreatesUsersTable()
    {
        await using var command = database.DataSource.CreateCommand("SELECT to_regclass('public.users') IS NOT NULL");

        var exists = (bool)(await command.ExecuteScalarAsync(Ct))!;

        Assert.True(exists);
    }

    [Fact]
    public async Task InitializeAsync_RunAgainOnExistingSchema_Succeeds()
    {
        // The fixture already ran it once; running it again must not fail (idempotent script).
        var exception = await Record.ExceptionAsync(
            () => new DatabaseInitializer(database.DataSource).InitializeAsync(Ct));

        Assert.Null(exception);
    }
}
