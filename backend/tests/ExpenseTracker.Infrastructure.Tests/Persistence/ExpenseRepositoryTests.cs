using ExpenseTracker.Application.Common;
using ExpenseTracker.Application.Expenses;
using ExpenseTracker.Domain.Expenses;
using ExpenseTracker.Domain.Users;
using ExpenseTracker.Infrastructure.Persistence;
using Npgsql;

namespace ExpenseTracker.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public class ExpenseRepositoryTests(PostgresFixture database)
{
    // Whole seconds: PostgreSQL stores microseconds, so sub-microsecond ticks would not round-trip.
    private static readonly DateTimeOffset CreatedAt = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(CreatedAt.UtcDateTime);

    private readonly ExpenseRepository _repository = new(database.DataSource);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Every test creates its own owner, so tests sharing the container never see each other's data.
    private async Task<Guid> CreateOwnerAsync()
    {
        var user = User.Create($"owner-{Guid.NewGuid():N}@example.com", "Owner", "S3cure-pass", p => p, CreatedAt).Value;
        await new UserRepository(database.DataSource).TryAddAsync(user, Ct);
        return user.Id;
    }

    private async Task<Guid> CategoryIdAsync(string name) =>
        (await new CategoryRepository(database.DataSource).ListAsync(Ct)).Single(category => category.Name == name).Id;

    private static Expense NewExpense(Guid ownerId, Guid categoryId, DateOnly date, string description = "Groceries", decimal amount = 25.50m) =>
        Expense.Create(ownerId, categoryId, description, amount, date, CreatedAt).Value;

    [Fact]
    public async Task AddAsync_ThenGetByIdForOwner_ReturnsAllFields()
    {
        var ownerId = await CreateOwnerAsync();
        var expense = NewExpense(ownerId, await CategoryIdAsync("Food"), Today.AddDays(-2), "Groceries", 1234.56m);

        await _repository.AddAsync(expense, Ct);
        var stored = await _repository.GetByIdAsync(expense.Id, ownerId, Ct);

        Assert.NotNull(stored);
        Assert.Equal(expense.UserId, stored.UserId);
        Assert.Equal(expense.CategoryId, stored.CategoryId);
        Assert.Equal("Groceries", stored.Description);
        Assert.Equal(1234.56m, stored.Amount);
        Assert.Equal(Today.AddDays(-2), stored.ExpenseDate);
        Assert.Equal(CreatedAt, stored.CreatedAt);
        Assert.Equal(CreatedAt, stored.UpdatedAt);
    }

    [Fact]
    public async Task GetByIdAsync_WithAnotherOwner_ReturnsNull()
    {
        var ownerId = await CreateOwnerAsync();
        var otherUserId = await CreateOwnerAsync();
        var expense = NewExpense(ownerId, await CategoryIdAsync("Food"), Today);
        await _repository.AddAsync(expense, Ct);

        var stored = await _repository.GetByIdAsync(expense.Id, otherUserId, Ct);

        Assert.Null(stored);
    }

    [Fact]
    public async Task ListAsync_ReturnsOnlyOwnersExpensesNewestDateFirst()
    {
        var ownerId = await CreateOwnerAsync();
        var otherUserId = await CreateOwnerAsync();
        var food = await CategoryIdAsync("Food");
        await _repository.AddAsync(NewExpense(ownerId, food, Today.AddDays(-5), "Older"), Ct);
        await _repository.AddAsync(NewExpense(otherUserId, food, Today, "Not mine"), Ct);
        await _repository.AddAsync(NewExpense(ownerId, food, Today.AddDays(-1), "Newer"), Ct);

        var page = await _repository.ListAsync(ownerId, DateRange.All, 1, 10, Ct);

        Assert.Equal(["Newer", "Older"], page.Items.Select(expense => expense.Description));
        Assert.Equal(2, page.TotalCount);
    }

    [Fact]
    public async Task ListAsync_ReturnsRequestedPageAndTotalCount()
    {
        var ownerId = await CreateOwnerAsync();
        var food = await CategoryIdAsync("Food");
        for (var day = 1; day <= 5; day++)
        {
            await _repository.AddAsync(NewExpense(ownerId, food, Today.AddDays(-day), $"Expense {day}"), Ct);
        }

        var page = await _repository.ListAsync(ownerId, DateRange.All, page: 2, pageSize: 2, Ct);

        Assert.Equal(["Expense 3", "Expense 4"], page.Items.Select(expense => expense.Description));
        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.PageSize);
        Assert.Equal(5, page.TotalCount);
    }

    [Fact]
    public async Task ListAsync_WithPageBeyondTheEnd_ReturnsNoItemsButKeepsTotal()
    {
        var ownerId = await CreateOwnerAsync();
        await _repository.AddAsync(NewExpense(ownerId, await CategoryIdAsync("Food"), Today), Ct);

        var page = await _repository.ListAsync(ownerId, DateRange.All, page: 5, pageSize: 10, Ct);

        Assert.Empty(page.Items);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task ListAsync_WhileAnotherRequestKeepsAddingAndDeleting_ReturnsItemsAndTotalFromTheSameSnapshot()
    {
        // The page and the total are two statements. If another request commits between them, the total must still
        // describe the same data as the items; otherwise the UI shows "4 expenses" next to 3 rows.
        var ownerId = await CreateOwnerAsync();
        var food = await CategoryIdAsync("Food");
        for (var day = 1; day <= 3; day++)
        {
            await _repository.AddAsync(NewExpense(ownerId, food, Today.AddDays(-day)), Ct);
        }

        using var stopWriting = new CancellationTokenSource();
        var writes = 0;
        var writer = Task.Run(async () =>
        {
            while (!stopWriting.IsCancellationRequested)
            {
                var extra = NewExpense(ownerId, food, Today);
                await _repository.AddAsync(extra, Ct);
                await _repository.DeleteAsync(extra.Id, ownerId, Ct);
                writes++;
            }
        }, Ct);

        var snapshots = new List<PagedList<Expense>>();
        try
        {
            for (var read = 0; read < 200; read++)
            {
                snapshots.Add(await _repository.ListAsync(ownerId, DateRange.All, page: 1, pageSize: 10, Ct));
            }
        }
        finally
        {
            // Stop the writer even if a read fails, so no background task outlives the test.
            await stopWriting.CancelAsync();
            await writer;
        }

        // Never more than 4 rows with a page size of 10, so a consistent page holds exactly TotalCount items.
        Assert.True(writes > 0, "The concurrent writer never ran, so the test proved nothing.");
        Assert.Equal(0, snapshots.Count(snapshot => snapshot.Items.Count != snapshot.TotalCount));
    }

    [Fact]
    public async Task ListAsync_WithRange_ReturnsOnlyExpensesInsideItIncludingBothEdgesOfTheMonth()
    {
        var ownerId = await CreateOwnerAsync();
        var food = await CategoryIdAsync("Food");
        await _repository.AddAsync(NewExpense(ownerId, food, new DateOnly(2026, 9, 30), "Last day of September"), Ct);
        await _repository.AddAsync(NewExpense(ownerId, food, new DateOnly(2026, 10, 1), "First day of October"), Ct);
        await _repository.AddAsync(NewExpense(ownerId, food, new DateOnly(2026, 10, 31), "Last day of October"), Ct);
        await _repository.AddAsync(NewExpense(ownerId, food, new DateOnly(2026, 11, 1), "First day of November"), Ct);
        var october = new DateRange(new DateOnly(2026, 10, 1), new DateOnly(2026, 11, 1));

        var page = await _repository.ListAsync(ownerId, october, 1, 10, Ct);

        Assert.Equal(["Last day of October", "First day of October"], page.Items.Select(expense => expense.Description));
        Assert.Equal(2, page.TotalCount);
    }

    [Fact]
    public async Task SummarizeAsync_ReturnsOwnersTotalsPerCategoryInRangeLargestFirst()
    {
        var ownerId = await CreateOwnerAsync();
        var otherUserId = await CreateOwnerAsync();
        var food = await CategoryIdAsync("Food");
        var transport = await CategoryIdAsync("Transport");
        var housing = await CategoryIdAsync("Housing");
        await _repository.AddAsync(NewExpense(ownerId, food, new DateOnly(2026, 10, 3), amount: 10m), Ct);
        await _repository.AddAsync(NewExpense(ownerId, food, new DateOnly(2026, 10, 31), amount: 15m), Ct);
        await _repository.AddAsync(NewExpense(ownerId, transport, new DateOnly(2026, 10, 1), amount: 7m), Ct);
        await _repository.AddAsync(NewExpense(ownerId, food, new DateOnly(2026, 9, 30), amount: 100m), Ct);
        await _repository.AddAsync(NewExpense(ownerId, housing, new DateOnly(2026, 11, 1), amount: 20m), Ct);
        await _repository.AddAsync(NewExpense(otherUserId, food, new DateOnly(2026, 10, 10), amount: 50m), Ct);
        var october = new DateRange(new DateOnly(2026, 10, 1), new DateOnly(2026, 11, 1));

        var totals = await _repository.SummarizeAsync(ownerId, october, Ct);

        Assert.Equal(
            [new CategoryTotal(food, "Food", 25m, 2), new CategoryTotal(transport, "Transport", 7m, 1)],
            totals);
    }

    [Fact]
    public async Task SummarizeAsync_AddsMoneyExactly()
    {
        // numeric(12,2) + decimal: 0.10 + 0.20 is exactly 0.30 (with binary floating point it would not be).
        var ownerId = await CreateOwnerAsync();
        var health = await CategoryIdAsync("Health");
        await _repository.AddAsync(NewExpense(ownerId, health, Today, amount: 0.10m), Ct);
        await _repository.AddAsync(NewExpense(ownerId, health, Today, amount: 0.20m), Ct);

        var totals = await _repository.SummarizeAsync(ownerId, DateRange.All, Ct);

        Assert.Equal(0.30m, Assert.Single(totals).Total);
    }

    [Fact]
    public async Task SummarizeAsync_WithNoExpensesInRange_ReturnsEmpty()
    {
        var ownerId = await CreateOwnerAsync();
        await _repository.AddAsync(NewExpense(ownerId, await CategoryIdAsync("Food"), new DateOnly(2026, 10, 15)), Ct);
        var january = new DateRange(new DateOnly(2026, 1, 1), new DateOnly(2026, 2, 1));

        var totals = await _repository.SummarizeAsync(ownerId, january, Ct);

        Assert.Empty(totals);
    }

    [Fact]
    public async Task UpdateAsync_ForOwner_PersistsChanges()
    {
        var ownerId = await CreateOwnerAsync();
        var expense = NewExpense(ownerId, await CategoryIdAsync("Food"), Today.AddDays(-3));
        await _repository.AddAsync(expense, Ct);
        var transport = await CategoryIdAsync("Transport");
        expense.Update(transport, "Taxi", 12.30m, Today.AddDays(-1), CreatedAt.AddHours(1));

        var updated = await _repository.UpdateAsync(expense, Ct);
        var stored = await _repository.GetByIdAsync(expense.Id, ownerId, Ct);

        Assert.True(updated);
        Assert.Equal(transport, stored?.CategoryId);
        Assert.Equal("Taxi", stored?.Description);
        Assert.Equal(12.30m, stored?.Amount);
        Assert.Equal(Today.AddDays(-1), stored?.ExpenseDate);
        Assert.Equal(CreatedAt.AddHours(1), stored?.UpdatedAt);
        Assert.Equal(CreatedAt, stored?.CreatedAt);
    }

    [Fact]
    public async Task UpdateAsync_WithAnotherOwner_ReturnsFalseAndChangesNothing()
    {
        var ownerId = await CreateOwnerAsync();
        var attackerId = await CreateOwnerAsync();
        var food = await CategoryIdAsync("Food");
        var expense = NewExpense(ownerId, food, Today, "Original");
        await _repository.AddAsync(expense, Ct);

        // Same id, different owner: the SQL must not touch the row.
        var forged = Expense.Restore(expense.Id, attackerId, food, "Hijacked", 1m, Today, CreatedAt, CreatedAt);
        var updated = await _repository.UpdateAsync(forged, Ct);
        var stored = await _repository.GetByIdAsync(expense.Id, ownerId, Ct);

        Assert.False(updated);
        Assert.Equal("Original", stored?.Description);
    }

    [Fact]
    public async Task DeleteAsync_ForOwner_RemovesTheExpense()
    {
        var ownerId = await CreateOwnerAsync();
        var expense = NewExpense(ownerId, await CategoryIdAsync("Food"), Today);
        await _repository.AddAsync(expense, Ct);

        var deleted = await _repository.DeleteAsync(expense.Id, ownerId, Ct);

        Assert.True(deleted);
        Assert.Null(await _repository.GetByIdAsync(expense.Id, ownerId, Ct));
    }

    [Fact]
    public async Task DeleteAsync_WithAnotherOwner_ReturnsFalseAndKeepsTheExpense()
    {
        var ownerId = await CreateOwnerAsync();
        var otherUserId = await CreateOwnerAsync();
        var expense = NewExpense(ownerId, await CategoryIdAsync("Food"), Today);
        await _repository.AddAsync(expense, Ct);

        var deleted = await _repository.DeleteAsync(expense.Id, otherUserId, Ct);

        Assert.False(deleted);
        Assert.NotNull(await _repository.GetByIdAsync(expense.Id, ownerId, Ct));
    }

    [Fact]
    public async Task AddAsync_WithUnknownCategory_IsRejectedByTheForeignKey()
    {
        // Second line of defense: even if a caller skipped validation, the database keeps data consistent.
        var ownerId = await CreateOwnerAsync();
        var expense = NewExpense(ownerId, Guid.CreateVersion7(), Today);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => _repository.AddAsync(expense, Ct));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, exception.SqlState);
    }
}
