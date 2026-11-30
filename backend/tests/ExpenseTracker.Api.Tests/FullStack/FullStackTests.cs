using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Application.Categories;
using ExpenseTracker.Application.Common;
using ExpenseTracker.Application.Expenses;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Tests.FullStack;

/// <summary>End-to-end journeys through HTTP, the production composition and a real PostgreSQL database.</summary>
public class FullStackTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private static readonly DateOnly Yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Guid> CategoryIdAsync(string name)
    {
        var categories = await _client.GetFromJsonAsync<List<CategoryResponse>>("/api/categories", Ct);
        return categories!.Single(category => category.Name == name).Id;
    }

    [Fact]
    public async Task UserCanRegisterLogInAndManageAnExpenseEndToEnd()
    {
        var token = (await _client.RegisterAndLoginAsync(Ct)).AccessToken;
        var food = await CategoryIdAsync("Food");
        var transport = await CategoryIdAsync("Transport");

        // Create
        var created = await _client.SendAsUserAsync(
            HttpMethod.Post, "/api/expenses", token, Ct,
            new { categoryId = food, description = "Supermarket", amount = 82.40m, expenseDate = Yesterday });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var expense = (await created.Content.ReadFromJsonAsync<ExpenseResponse>(Ct))!;

        // Read back through the list and the monthly summary (SQL paging, JOIN and SUM)
        var month = $"{Yesterday.Year:D4}-{Yesterday.Month:D2}";
        var list = await _client.SendAsUserAsync(HttpMethod.Get, $"/api/expenses?month={month}", token, Ct);
        var page = await list.Content.ReadFromJsonAsync<PagedList<ExpenseResponse>>(Ct);
        Assert.Equal(expense.Id, Assert.Single(page!.Items).Id);

        var summary = await _client.SendAsUserAsync(HttpMethod.Get, $"/api/expenses/summary?month={month}", token, Ct);
        Assert.Equal(82.40m, (await summary.Content.ReadFromJsonAsync<ExpenseSummaryResponse>(Ct))!.Total);

        // Update
        var updated = await _client.SendAsUserAsync(
            HttpMethod.Put, $"/api/expenses/{expense.Id}", token, Ct,
            new { categoryId = transport, description = "Taxi", amount = 12.30m, expenseDate = Yesterday });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var stored = await _client.SendAsUserAsync(HttpMethod.Get, $"/api/expenses/{expense.Id}", token, Ct);
        var afterUpdate = (await stored.Content.ReadFromJsonAsync<ExpenseResponse>(Ct))!;
        Assert.Equal(("Taxi", "Transport", 12.30m), (afterUpdate.Description, afterUpdate.CategoryName, afterUpdate.Amount));

        // Delete
        var deleted = await _client.SendAsUserAsync(HttpMethod.Delete, $"/api/expenses/{expense.Id}", token, Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        var gone = await _client.SendAsUserAsync(HttpMethod.Get, $"/api/expenses/{expense.Id}", token, Ct);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [Fact]
    public async Task AnotherUserCannotReadChangeOrDeleteTheExpense()
    {
        var ownerToken = (await _client.RegisterAndLoginAsync(Ct)).AccessToken;
        var otherToken = (await _client.RegisterAndLoginAsync(Ct)).AccessToken;
        var food = await CategoryIdAsync("Food");
        var created = await _client.SendAsUserAsync(
            HttpMethod.Post, "/api/expenses", ownerToken, Ct,
            new { categoryId = food, description = "Private", amount = 10m, expenseDate = Yesterday });
        var expense = (await created.Content.ReadFromJsonAsync<ExpenseResponse>(Ct))!;
        var url = $"/api/expenses/{expense.Id}";

        var read = await _client.SendAsUserAsync(HttpMethod.Get, url, otherToken, Ct);
        var change = await _client.SendAsUserAsync(
            HttpMethod.Put, url, otherToken, Ct,
            new { categoryId = food, description = "Hijacked", amount = 1m, expenseDate = Yesterday });
        var delete = await _client.SendAsUserAsync(HttpMethod.Delete, url, otherToken, Ct);
        var ownerView = await _client.SendAsUserAsync(HttpMethod.Get, url, ownerToken, Ct);

        Assert.Equal(
            [HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.NotFound],
            new[] { read.StatusCode, change.StatusCode, delete.StatusCode });
        Assert.Equal("Private", (await ownerView.Content.ReadFromJsonAsync<ExpenseResponse>(Ct))!.Description);
    }

    // PostgreSQL text cannot store U+0000 (SQLSTATE 22021). Every text input must stop it before the database,
    // otherwise the request ends in a 500.
    [Theory]
    [InlineData("email")]
    [InlineData("displayName")]
    public async Task RegisteringWithANullCharacterIsAValidationErrorNotAServerError(string field)
    {
        var email = ApiTestHelpers.UniqueEmail();
        var body = field == "email"
            ? new { email = email.Replace("@", "\u0000@", StringComparison.Ordinal), displayName = "Ana", password = ApiTestHelpers.Password }
            : new { email, displayName = "A\u0000na", password = ApiTestHelpers.Password };

        var response = await _client.PostAsJsonAsync("/api/users", body, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.Contains(field, problem!.Errors.Keys);
    }

    [Fact]
    public async Task LoggingInWithANullCharacterInTheEmailIsAnsweredAsInvalidCredentials()
    {
        var response = await _client.LoginAsync("a\u0000b@example.com", ApiTestHelpers.Password, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ExpenseDescriptionWithANullCharacterIsAValidationErrorNotAServerError()
    {
        var token = (await _client.RegisterAndLoginAsync(Ct)).AccessToken;

        var response = await _client.SendAsUserAsync(
            HttpMethod.Post, "/api/expenses", token, Ct,
            new { categoryId = await CategoryIdAsync("Food"), description = "Pay\u0000rent", amount = 10m, expenseDate = Yesterday });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.Contains("description", problem!.Errors.Keys);
    }

    [Fact]
    public async Task RegisteringTheSameEmailTwiceIsRejectedByTheDatabaseConstraint()
    {
        var email = ApiTestHelpers.UniqueEmail();
        await _client.RegisterAsync(email, Ct);

        var duplicate = await _client.RegisterAsync(email.ToUpperInvariant(), Ct);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }
}
