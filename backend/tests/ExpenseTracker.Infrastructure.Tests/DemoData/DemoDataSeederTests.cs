using ExpenseTracker.Application.Common;
using ExpenseTracker.Infrastructure.DemoData;
using ExpenseTracker.Infrastructure.Persistence;
using ExpenseTracker.Infrastructure.Security;
using ExpenseTracker.Infrastructure.Tests.Persistence;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Npgsql;

namespace ExpenseTracker.Infrastructure.Tests.DemoData;

[Collection(PostgresCollection.Name)]
public class DemoDataSeederTests(PostgresFixture database)
{
    private const string DemoPassword = "Demo-password-for-tests";
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static DemoDataSeeder CreateSeeder(NpgsqlDataSource dataSource, bool enabled) =>
        new(
            new UserRepository(dataSource),
            new ExpenseRepository(dataSource),
            new CategoryRepository(dataSource),
            new IdentityPasswordHasher(),
            new FakeTimeProvider(Now),
            Options.Create(new DemoDataOptions { Enabled = enabled, Password = DemoPassword }));

    private static async Task<long> CountAsync(NpgsqlDataSource dataSource, string table)
    {
        await using var command = dataSource.CreateCommand($"SELECT count(*) FROM {table}");
        return (long)(await command.ExecuteScalarAsync(Ct))!;
    }

    [Fact]
    public async Task SeedAsync_WhenEnabled_CreatesDemoAccountsThatCanLogIn()
    {
        await using var dataSource = await database.CreateIsolatedDatabaseAsync();

        await CreateSeeder(dataSource, enabled: true).SeedAsync(Ct);

        var hasher = new IdentityPasswordHasher();
        foreach (var account in DemoAccounts.All)
        {
            var user = await new UserRepository(dataSource).GetByEmailAsync(account.Email, Ct);
            Assert.NotNull(user);
            Assert.Equal(account.DisplayName, user.DisplayName);
            Assert.True(hasher.Verify(user.PasswordHash, DemoPassword));
        }
    }

    [Fact]
    public async Task SeedAsync_WhenEnabled_CreatesEachAccountsExpensesWithinTheLastTwoMonths()
    {
        await using var dataSource = await database.CreateIsolatedDatabaseAsync();

        await CreateSeeder(dataSource, enabled: true).SeedAsync(Ct);

        foreach (var account in DemoAccounts.All)
        {
            var user = await new UserRepository(dataSource).GetByEmailAsync(account.Email, Ct);
            var page = await new ExpenseRepository(dataSource).ListAsync(user!.Id, DateRange.All, 1, 50, Ct);

            Assert.Equal(account.Expenses.Count, page.TotalCount);
            Assert.All(page.Items, expense => Assert.InRange(expense.ExpenseDate, Today.AddDays(-60), Today));
        }
    }

    [Fact]
    public async Task SeedAsync_RunTwice_DoesNotDuplicateAccountsOrExpenses()
    {
        await using var dataSource = await database.CreateIsolatedDatabaseAsync();
        var seeder = CreateSeeder(dataSource, enabled: true);

        await seeder.SeedAsync(Ct);
        await seeder.SeedAsync(Ct);

        Assert.Equal(DemoAccounts.All.Count, await CountAsync(dataSource, "users"));
        Assert.Equal(DemoAccounts.All.Sum(account => account.Expenses.Count), await CountAsync(dataSource, "expenses"));
    }

    [Fact]
    public async Task SeedAsync_WhenDisabled_CreatesNothing()
    {
        await using var dataSource = await database.CreateIsolatedDatabaseAsync();

        await CreateSeeder(dataSource, enabled: false).SeedAsync(Ct);

        Assert.Equal(0, await CountAsync(dataSource, "users"));
        Assert.Equal(0, await CountAsync(dataSource, "expenses"));
    }
}
