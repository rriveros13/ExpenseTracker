using ExpenseTracker.Infrastructure.Persistence;

namespace ExpenseTracker.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public class CategoryRepositoryTests(PostgresFixture database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ListAsync_ReturnsTheCatalogSortedByName()
    {
        var categories = await new CategoryRepository(database.DataSource).ListAsync(Ct);

        Assert.Equal(
            ["Education", "Entertainment", "Food", "Health", "Housing", "Other", "Transport", "Utilities"],
            categories.Select(category => category.Name));
        Assert.All(categories, category => Assert.NotEqual(Guid.Empty, category.Id));
    }
}
