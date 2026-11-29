using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Application.Common;
using ExpenseTracker.Application.Expenses;
using ExpenseTracker.Application.Tests.Fakes;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Tests;

public class ExpensesEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // The API uses the real clock, so dates are relative to the real "today".
    private static readonly DateOnly Yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static object ValidBody(string description = "Groceries", decimal amount = 25.50m) => new
    {
        categoryId = InMemoryCategoryRepository.Food.Id,
        description,
        amount,
        expenseDate = Yesterday,
    };

    private async Task<string> NewUserTokenAsync() => (await _client.RegisterAndLoginAsync(Ct)).AccessToken;

    private async Task<ExpenseResponse> CreateExpenseAsync(string token, string description = "Groceries")
    {
        var response = await _client.SendAsUserAsync(HttpMethod.Post, "/api/expenses", token, Ct, ValidBody(description));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ExpenseResponse>(Ct))!;
    }

    [Fact]
    public async Task List_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/expenses", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithValidData_Returns201WithLocationAndExpense()
    {
        var token = await NewUserTokenAsync();

        var response = await _client.SendAsUserAsync(HttpMethod.Post, "/api/expenses", token, Ct, ValidBody());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var expense = await response.Content.ReadFromJsonAsync<ExpenseResponse>(Ct);
        Assert.NotNull(expense);
        Assert.EndsWith($"/api/expenses/{expense.Id}", response.Headers.Location?.ToString());
        Assert.Equal("Food", expense.CategoryName);
        Assert.Equal(25.50m, expense.Amount);
        Assert.Equal(Yesterday, expense.ExpenseDate);
    }

    [Fact]
    public async Task Create_WithInvalidData_Returns400WithErrorsPerField()
    {
        var token = await NewUserTokenAsync();
        var body = new { categoryId = (Guid?)null, description = "", amount = 0m, expenseDate = Yesterday.AddDays(10) };

        var response = await _client.SendAsUserAsync(HttpMethod.Post, "/api/expenses", token, Ct, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.NotNull(problem);
        Assert.Equal(["amount", "categoryId", "description", "expenseDate"], problem.Errors.Keys.Order());
    }

    [Fact]
    public async Task Create_WithUnknownCategory_Returns400OnCategoryField()
    {
        var token = await NewUserTokenAsync();
        var body = new { categoryId = Guid.CreateVersion7(), description = "Groceries", amount = 10m, expenseDate = Yesterday };

        var response = await _client.SendAsUserAsync(HttpMethod.Post, "/api/expenses", token, Ct, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.Equal(["categoryId"], problem?.Errors.Keys);
    }

    [Fact]
    public async Task Create_WithAmountThatIsNotANumber_Returns400()
    {
        var token = await NewUserTokenAsync();
        var body = new { categoryId = InMemoryCategoryRepository.Food.Id, description = "Groceries", amount = "lots", expenseDate = Yesterday };

        var response = await _client.SendAsUserAsync(HttpMethod.Post, "/api/expenses", token, Ct, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithOwnExpense_Returns200()
    {
        var token = await NewUserTokenAsync();
        var created = await CreateExpenseAsync(token);

        var response = await _client.SendAsUserAsync(HttpMethod.Get, $"/api/expenses/{created.Id}", token, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(created, await response.Content.ReadFromJsonAsync<ExpenseResponse>(Ct));
    }

    [Fact]
    public async Task GetById_WithAnotherUsersExpense_Returns404()
    {
        var ownerToken = await NewUserTokenAsync();
        var otherToken = await NewUserTokenAsync();
        var created = await CreateExpenseAsync(ownerToken);

        var response = await _client.SendAsUserAsync(HttpMethod.Get, $"/api/expenses/{created.Id}", otherToken, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsOnlyOwnExpensesWithPagingTotals()
    {
        var token = await NewUserTokenAsync();
        var otherToken = await NewUserTokenAsync();
        await CreateExpenseAsync(token, "One");
        await CreateExpenseAsync(token, "Two");
        await CreateExpenseAsync(token, "Three");
        await CreateExpenseAsync(otherToken, "Not mine");

        var response = await _client.SendAsUserAsync(HttpMethod.Get, "/api/expenses?page=1&pageSize=2", token, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedList<ExpenseResponse>>(Ct);
        Assert.NotNull(page);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.DoesNotContain(page.Items, item => item.Description == "Not mine");
    }

    [Fact]
    public async Task List_WithoutPagingParameters_UsesDefaults()
    {
        var token = await NewUserTokenAsync();

        var response = await _client.SendAsUserAsync(HttpMethod.Get, "/api/expenses", token, Ct);

        var page = await response.Content.ReadFromJsonAsync<PagedList<ExpenseResponse>>(Ct);
        Assert.Equal(Paging.DefaultPage, page?.Page);
        Assert.Equal(Paging.DefaultPageSize, page?.PageSize);
    }

    [Fact]
    public async Task List_WithPageSizeAboveMax_Returns400()
    {
        var token = await NewUserTokenAsync();

        var response = await _client.SendAsUserAsync(
            HttpMethod.Get, $"/api/expenses?pageSize={Paging.MaxPageSize + 1}", token, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_WithOwnExpense_Returns200WithChanges()
    {
        var token = await NewUserTokenAsync();
        var created = await CreateExpenseAsync(token);
        var body = new { categoryId = InMemoryCategoryRepository.Transport.Id, description = "Taxi", amount = 12.30m, expenseDate = Yesterday };

        var response = await _client.SendAsUserAsync(HttpMethod.Put, $"/api/expenses/{created.Id}", token, Ct, body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<ExpenseResponse>(Ct);
        Assert.Equal("Taxi", updated?.Description);
        Assert.Equal("Transport", updated?.CategoryName);
        Assert.Equal(12.30m, updated?.Amount);
    }

    [Fact]
    public async Task Update_WithAnotherUsersExpense_Returns404AndChangesNothing()
    {
        var ownerToken = await NewUserTokenAsync();
        var otherToken = await NewUserTokenAsync();
        var created = await CreateExpenseAsync(ownerToken, "Original");

        var response = await _client.SendAsUserAsync(
            HttpMethod.Put, $"/api/expenses/{created.Id}", otherToken, Ct, ValidBody("Hijacked"));
        var stored = await _client.SendAsUserAsync(HttpMethod.Get, $"/api/expenses/{created.Id}", ownerToken, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Original", (await stored.Content.ReadFromJsonAsync<ExpenseResponse>(Ct))?.Description);
    }

    [Fact]
    public async Task Update_WithInvalidData_Returns400()
    {
        var token = await NewUserTokenAsync();
        var created = await CreateExpenseAsync(token);

        var response = await _client.SendAsUserAsync(
            HttpMethod.Put, $"/api/expenses/{created.Id}", token, Ct, ValidBody(description: "", amount: -1m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Delete_WithOwnExpense_Returns204AndTheExpenseIsGone()
    {
        var token = await NewUserTokenAsync();
        var created = await CreateExpenseAsync(token);

        var response = await _client.SendAsUserAsync(HttpMethod.Delete, $"/api/expenses/{created.Id}", token, Ct);
        var afterDelete = await _client.SendAsUserAsync(HttpMethod.Get, $"/api/expenses/{created.Id}", token, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task Delete_WithAnotherUsersExpense_Returns404AndKeepsIt()
    {
        var ownerToken = await NewUserTokenAsync();
        var otherToken = await NewUserTokenAsync();
        var created = await CreateExpenseAsync(ownerToken);

        var response = await _client.SendAsUserAsync(HttpMethod.Delete, $"/api/expenses/{created.Id}", otherToken, Ct);
        var stillThere = await _client.SendAsUserAsync(HttpMethod.Get, $"/api/expenses/{created.Id}", ownerToken, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
    }
}
