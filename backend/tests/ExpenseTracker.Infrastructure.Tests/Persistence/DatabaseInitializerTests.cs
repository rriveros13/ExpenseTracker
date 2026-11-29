using ExpenseTracker.Infrastructure.Persistence;

namespace ExpenseTracker.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public class DatabaseInitializerTests(PostgresFixture database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("users")]
    [InlineData("categories")]
    [InlineData("expenses")]
    public async Task InitializeAsync_CreatesTable(string table)
    {
        await using var command = database.DataSource.CreateCommand("SELECT to_regclass(@table) IS NOT NULL");
        command.Parameters.AddWithValue("table", $"public.{table}");

        var exists = (bool)(await command.ExecuteScalarAsync(Ct))!;

        Assert.True(exists);
    }

    [Fact]
    public async Task InitializeAsync_SeedsTheCategoryCatalog()
    {
        Assert.Equal(8, await CountCategoriesAsync());
    }

    [Fact]
    public async Task InitializeAsync_RunAgainOnExistingSchema_SucceedsWithoutDuplicatingCategories()
    {
        // The fixture already ran it once; running it again must not fail nor duplicate reference data.
        var exception = await Record.ExceptionAsync(
            () => new DatabaseInitializer(database.DataSource).InitializeAsync(Ct));

        Assert.Null(exception);
        Assert.Equal(8, await CountCategoriesAsync());
    }

    private async Task<long> CountCategoriesAsync()
    {
        await using var command = database.DataSource.CreateCommand("SELECT count(*) FROM categories");
        return (long)(await command.ExecuteScalarAsync(Ct))!;
    }
}
