using ExpenseTracker.Application.Common;
using ExpenseTracker.Application.Expenses;
using ExpenseTracker.Application.Tests.Fakes;
using ExpenseTracker.Domain.Common;
using ExpenseTracker.Domain.Expenses;
using Microsoft.Extensions.Time.Testing;

namespace ExpenseTracker.Application.Tests.Expenses;

public class ExpenseServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    private readonly Guid _ownerId = Guid.CreateVersion7();
    private readonly Guid _otherUserId = Guid.CreateVersion7();
    private readonly InMemoryExpenseRepository _expenses = new();
    private readonly FakeTimeProvider _time = new(Now);
    private readonly ExpenseService _service;

    public ExpenseServiceTests()
    {
        _service = new ExpenseService(_expenses, new InMemoryCategoryRepository(), _time);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static ExpenseRequest ValidRequest(string description = "Groceries", decimal amount = 25.50m) =>
        new(InMemoryCategoryRepository.Food.Id, description, amount, Today.AddDays(-1));

    private Expense SeedExpense(
        Guid ownerId, DateOnly date, string description = "Seeded", Guid? categoryId = null, decimal amount = 10m)
    {
        var expense = Expense.Create(
            ownerId, categoryId ?? InMemoryCategoryRepository.Food.Id, description, amount, date, Now).Value;
        _expenses.Add(expense);
        return expense;
    }

    [Fact]
    public async Task CreateAsync_WithValidData_StoresExpenseAndReturnsItWithCategoryName()
    {
        var result = await _service.CreateAsync(_ownerId, ValidRequest(), Ct);

        Assert.True(result.IsSuccess);
        var stored = Assert.Single(_expenses.Stored);
        Assert.Equal(stored.Id, result.Value.Id);
        Assert.Equal(_ownerId, stored.UserId);
        Assert.Equal("Food", result.Value.CategoryName);
        Assert.Equal(25.50m, result.Value.Amount);
        Assert.Equal(Now, result.Value.CreatedAt);
    }

    [Fact]
    public async Task CreateAsync_WithInvalidData_ReturnsValidationErrorsAndStoresNothing()
    {
        var result = await _service.CreateAsync(_ownerId, new ExpenseRequest(null, "", 0m, null), Ct);

        Assert.Equal(4, result.Errors.Count);
        Assert.All(result.Errors, error => Assert.Equal(ErrorType.Validation, error.Type));
        Assert.Empty(_expenses.Stored);
    }

    [Fact]
    public async Task CreateAsync_WithUnknownCategory_ReturnsCategoryNotFound()
    {
        var request = ValidRequest() with { CategoryId = Guid.CreateVersion7() };

        var result = await _service.CreateAsync(_ownerId, request, Ct);

        Assert.Equal(ExpenseErrors.CategoryNotFound, Assert.Single(result.Errors));
        Assert.Empty(_expenses.Stored);
    }

    [Fact]
    public async Task CreateAsync_WithUnknownCategoryAndInvalidAmount_ReturnsBothErrors()
    {
        var request = ValidRequest(amount: -1m) with { CategoryId = Guid.CreateVersion7() };

        var result = await _service.CreateAsync(_ownerId, request, Ct);

        Assert.Equal(2, result.Errors.Count);
        Assert.Contains(ExpenseErrors.CategoryNotFound, result.Errors);
        Assert.Contains(ExpenseErrors.AmountNotPositive, result.Errors);
    }

    [Fact]
    public async Task GetAsync_WithOwnExpense_ReturnsIt()
    {
        var expense = SeedExpense(_ownerId, Today);

        var result = await _service.GetAsync(_ownerId, expense.Id, Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(expense.Id, result.Value.Id);
        Assert.Equal("Food", result.Value.CategoryName);
    }

    [Fact]
    public async Task GetAsync_WithAnotherUsersExpense_ReturnsNotFound()
    {
        var expense = SeedExpense(_otherUserId, Today);

        var result = await _service.GetAsync(_ownerId, expense.Id, Ct);

        Assert.Equal(ExpenseErrors.NotFound, Assert.Single(result.Errors));
    }

    [Fact]
    public async Task GetAsync_WithUnknownId_ReturnsNotFound()
    {
        var result = await _service.GetAsync(_ownerId, Guid.CreateVersion7(), Ct);

        Assert.Equal(ExpenseErrors.NotFound, Assert.Single(result.Errors));
    }

    [Fact]
    public async Task ListAsync_ReturnsOnlyOwnExpensesNewestFirst()
    {
        SeedExpense(_ownerId, Today.AddDays(-5), "Older");
        SeedExpense(_otherUserId, Today, "Not mine");
        SeedExpense(_ownerId, Today.AddDays(-1), "Newer");

        var result = await _service.ListAsync(_ownerId, new ExpenseListQuery(), Ct);

        Assert.Equal(["Newer", "Older"], result.Value.Items.Select(item => item.Description));
        Assert.Equal(2, result.Value.TotalCount);
    }

    [Fact]
    public async Task ListAsync_ReturnsRequestedPageWithTotals()
    {
        for (var day = 1; day <= 5; day++)
        {
            SeedExpense(_ownerId, Today.AddDays(-day), $"Expense {day}");
        }

        var result = await _service.ListAsync(_ownerId, new ExpenseListQuery(Page: 2, PageSize: 2), Ct);

        Assert.Equal(["Expense 3", "Expense 4"], result.Value.Items.Select(item => item.Description));
        Assert.Equal(2, result.Value.Page);
        Assert.Equal(2, result.Value.PageSize);
        Assert.Equal(5, result.Value.TotalCount);
        Assert.Equal(3, result.Value.TotalPages);
    }

    [Theory]
    [InlineData(0, 10, "page")]
    [InlineData(1, 0, "pageSize")]
    [InlineData(1, Paging.MaxPageSize + 1, "pageSize")]
    public async Task ListAsync_WithInvalidPaging_ReturnsValidationError(int page, int pageSize, string field)
    {
        var result = await _service.ListAsync(_ownerId, new ExpenseListQuery(Page: page, PageSize: pageSize), Ct);

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(field, error.Field);
    }

    [Fact]
    public async Task ListAsync_WithMonth_ReturnsOnlyThatMonthIncludingItsFirstAndLastDay()
    {
        SeedExpense(_ownerId, new DateOnly(2026, 9, 30), "Last day of September");
        SeedExpense(_ownerId, new DateOnly(2026, 10, 1), "First day of October");
        SeedExpense(_ownerId, new DateOnly(2026, 10, 31), "Last day of October");
        SeedExpense(_ownerId, new DateOnly(2026, 11, 1), "First day of November");

        var result = await _service.ListAsync(_ownerId, new ExpenseListQuery(Month: "2026-10"), Ct);

        Assert.Equal(
            ["Last day of October", "First day of October"],
            result.Value.Items.Select(item => item.Description));
    }

    [Fact]
    public async Task ListAsync_WithInvalidMonth_ReturnsMonthError()
    {
        var result = await _service.ListAsync(_ownerId, new ExpenseListQuery(Month: "2026-13"), Ct);

        Assert.Equal(MonthPeriod.InvalidFormat, Assert.Single(result.Errors));
    }

    [Fact]
    public async Task ListAsync_WithInvalidMonthAndPage_ReturnsBothErrors()
    {
        var result = await _service.ListAsync(_ownerId, new ExpenseListQuery(Month: "October", Page: 0), Ct);

        Assert.Equal(2, result.Errors.Count);
        Assert.Contains(MonthPeriod.InvalidFormat, result.Errors);
        Assert.Contains(Paging.PageInvalid, result.Errors);
    }

    [Fact]
    public async Task GetSummaryAsync_WithMonth_ReturnsOverallAndPerCategoryTotals()
    {
        SeedExpense(_ownerId, new DateOnly(2026, 11, 3), amount: 10m);
        SeedExpense(_ownerId, new DateOnly(2026, 11, 10), amount: 15m);
        SeedExpense(_ownerId, new DateOnly(2026, 11, 5), categoryId: InMemoryCategoryRepository.Transport.Id, amount: 7m);
        SeedExpense(_ownerId, new DateOnly(2026, 10, 20), amount: 100m);
        SeedExpense(_otherUserId, new DateOnly(2026, 11, 4), amount: 50m);

        var result = await _service.GetSummaryAsync(_ownerId, "2026-11", Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal("2026-11", result.Value.Month);
        Assert.Equal(32m, result.Value.Total);
        Assert.Equal(3, result.Value.Count);
        Assert.Equal(
            [
                new CategoryTotal(InMemoryCategoryRepository.Food.Id, "Food", 25m, 2),
                new CategoryTotal(InMemoryCategoryRepository.Transport.Id, "Transport", 7m, 1),
            ],
            result.Value.ByCategory);
    }

    [Fact]
    public async Task GetSummaryAsync_WithoutMonth_UsesTheCurrentUtcMonth()
    {
        SeedExpense(_ownerId, Today, amount: 12m);

        var result = await _service.GetSummaryAsync(_ownerId, null, Ct);

        Assert.Equal("2026-11", result.Value.Month);
        Assert.Equal(12m, result.Value.Total);
    }

    [Fact]
    public async Task GetSummaryAsync_ForMonthWithoutExpenses_ReturnsZeroTotals()
    {
        var result = await _service.GetSummaryAsync(_ownerId, "2026-01", Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(0m, result.Value.Total);
        Assert.Equal(0, result.Value.Count);
        Assert.Empty(result.Value.ByCategory);
    }

    [Fact]
    public async Task GetSummaryAsync_WithInvalidMonth_ReturnsMonthError()
    {
        var result = await _service.GetSummaryAsync(_ownerId, "2026/11", Ct);

        Assert.Equal(MonthPeriod.InvalidFormat, Assert.Single(result.Errors));
    }

    [Fact]
    public async Task UpdateAsync_WithOwnExpense_SavesChangesAndReturnsThem()
    {
        var expense = SeedExpense(_ownerId, Today.AddDays(-2));
        _time.Advance(TimeSpan.FromHours(1));
        var request = new ExpenseRequest(InMemoryCategoryRepository.Transport.Id, "Taxi", 12.30m, Today);

        var result = await _service.UpdateAsync(_ownerId, expense.Id, request, Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal("Transport", result.Value.CategoryName);
        Assert.Equal(Now.AddHours(1), result.Value.UpdatedAt);
        var stored = Assert.Single(_expenses.Stored);
        Assert.Equal("Taxi", stored.Description);
        Assert.Equal(12.30m, stored.Amount);
    }

    [Fact]
    public async Task UpdateAsync_WithAnotherUsersExpense_ReturnsNotFoundAndChangesNothing()
    {
        var expense = SeedExpense(_otherUserId, Today, "Not mine");

        var result = await _service.UpdateAsync(_ownerId, expense.Id, ValidRequest("Hijacked"), Ct);

        Assert.Equal(ExpenseErrors.NotFound, Assert.Single(result.Errors));
        Assert.Equal("Not mine", Assert.Single(_expenses.Stored).Description);
    }

    [Fact]
    public async Task UpdateAsync_WithInvalidData_ReturnsErrorsAndChangesNothing()
    {
        var expense = SeedExpense(_ownerId, Today, "Original");

        var result = await _service.UpdateAsync(_ownerId, expense.Id, new ExpenseRequest(null, "", -1m, null), Ct);

        Assert.True(result.IsFailure);
        Assert.Equal("Original", Assert.Single(_expenses.Stored).Description);
    }

    [Fact]
    public async Task UpdateAsync_WithUnknownCategory_ReturnsCategoryNotFound()
    {
        var expense = SeedExpense(_ownerId, Today);
        var request = ValidRequest() with { CategoryId = Guid.CreateVersion7() };

        var result = await _service.UpdateAsync(_ownerId, expense.Id, request, Ct);

        Assert.Equal(ExpenseErrors.CategoryNotFound, Assert.Single(result.Errors));
    }

    [Fact]
    public async Task DeleteAsync_WithOwnExpense_RemovesIt()
    {
        var expense = SeedExpense(_ownerId, Today);

        var result = await _service.DeleteAsync(_ownerId, expense.Id, Ct);

        Assert.True(result.IsSuccess);
        Assert.Empty(_expenses.Stored);
    }

    [Fact]
    public async Task DeleteAsync_WithAnotherUsersExpense_ReturnsNotFoundAndKeepsIt()
    {
        var expense = SeedExpense(_otherUserId, Today);

        var result = await _service.DeleteAsync(_ownerId, expense.Id, Ct);

        Assert.Equal(ExpenseErrors.NotFound, Assert.Single(result.Errors));
        Assert.Single(_expenses.Stored);
    }
}
