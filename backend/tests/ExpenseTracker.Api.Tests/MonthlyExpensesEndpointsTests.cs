using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Application.Common;
using ExpenseTracker.Application.Expenses;
using ExpenseTracker.Application.Tests.Fakes;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Tests;

/// <summary>Month filter on the list and the monthly summary. The API uses the real clock, so dates derive from today.</summary>
public class MonthlyExpensesEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);
    private static readonly DateOnly FirstDayOfLastMonth = new DateOnly(Today.Year, Today.Month, 1).AddMonths(-1);

    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string MonthOf(DateOnly date) => $"{date.Year:D4}-{date.Month:D2}";

    private async Task<string> NewUserTokenAsync() => (await _client.RegisterAndLoginAsync(Ct)).AccessToken;

    private async Task CreateExpenseAsync(string token, DateOnly date, decimal amount, Guid categoryId, string description = "Expense")
    {
        var body = new { categoryId, description, amount, expenseDate = date };
        var response = await _client.SendAsUserAsync(HttpMethod.Post, "/api/expenses", token, Ct, body);
        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task List_WithMonth_ReturnsOnlyExpensesOfThatMonth()
    {
        var token = await NewUserTokenAsync();
        await CreateExpenseAsync(token, Today, 10m, InMemoryCategoryRepository.Food.Id, "This month");
        await CreateExpenseAsync(token, FirstDayOfLastMonth, 10m, InMemoryCategoryRepository.Food.Id, "Last month");

        var response = await _client.SendAsUserAsync(
            HttpMethod.Get, $"/api/expenses?month={MonthOf(FirstDayOfLastMonth)}", token, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedList<ExpenseResponse>>(Ct);
        Assert.Equal(["Last month"], page?.Items.Select(item => item.Description));
    }

    [Fact]
    public async Task List_WithInvalidMonth_Returns400OnMonthField()
    {
        var token = await NewUserTokenAsync();

        var response = await _client.SendAsUserAsync(HttpMethod.Get, "/api/expenses?month=2026-13", token, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.Equal(["month"], problem?.Errors.Keys);
    }

    [Fact]
    public async Task Summary_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/expenses/summary", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Summary_WithMonth_ReturnsOwnTotalsPerCategoryLargestFirst()
    {
        var token = await NewUserTokenAsync();
        var otherToken = await NewUserTokenAsync();
        await CreateExpenseAsync(token, FirstDayOfLastMonth, 10m, InMemoryCategoryRepository.Food.Id);
        await CreateExpenseAsync(token, FirstDayOfLastMonth, 15m, InMemoryCategoryRepository.Food.Id);
        await CreateExpenseAsync(token, FirstDayOfLastMonth, 7m, InMemoryCategoryRepository.Transport.Id);
        await CreateExpenseAsync(token, Today, 100m, InMemoryCategoryRepository.Food.Id);
        await CreateExpenseAsync(otherToken, FirstDayOfLastMonth, 50m, InMemoryCategoryRepository.Food.Id);

        var response = await _client.SendAsUserAsync(
            HttpMethod.Get, $"/api/expenses/summary?month={MonthOf(FirstDayOfLastMonth)}", token, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summary = await response.Content.ReadFromJsonAsync<ExpenseSummaryResponse>(Ct);
        Assert.NotNull(summary);
        Assert.Equal(MonthOf(FirstDayOfLastMonth), summary.Month);
        Assert.Equal(32m, summary.Total);
        Assert.Equal(3, summary.Count);
        Assert.Equal(
            [
                new CategoryTotal(InMemoryCategoryRepository.Food.Id, "Food", 25m, 2),
                new CategoryTotal(InMemoryCategoryRepository.Transport.Id, "Transport", 7m, 1),
            ],
            summary.ByCategory);
    }

    [Fact]
    public async Task Summary_WithoutMonth_UsesTheCurrentMonth()
    {
        var token = await NewUserTokenAsync();
        await CreateExpenseAsync(token, Today, 12m, InMemoryCategoryRepository.Health.Id);

        var response = await _client.SendAsUserAsync(HttpMethod.Get, "/api/expenses/summary", token, Ct);

        var summary = await response.Content.ReadFromJsonAsync<ExpenseSummaryResponse>(Ct);
        Assert.Equal(MonthOf(Today), summary?.Month);
        Assert.Equal(12m, summary?.Total);
    }

    [Theory]
    [InlineData("/api/expenses?month=9999-12")]
    [InlineData("/api/expenses/summary?month=9999-12")]
    [InlineData("/api/expenses?month=1899-12")]
    public async Task MonthOutsideTheSupportedYears_Returns400InsteadOfAServerError(string url)
    {
        var token = await NewUserTokenAsync();

        var response = await _client.SendAsUserAsync(HttpMethod.Get, url, token, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Summary_WithInvalidMonth_Returns400()
    {
        var token = await NewUserTokenAsync();

        var response = await _client.SendAsUserAsync(HttpMethod.Get, "/api/expenses/summary?month=nov", token, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
