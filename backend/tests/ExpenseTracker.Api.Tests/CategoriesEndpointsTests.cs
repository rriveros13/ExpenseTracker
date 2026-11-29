using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Application.Categories;
using ExpenseTracker.Application.Tests.Fakes;

namespace ExpenseTracker.Api.Tests;

public class CategoriesEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_WithoutToken_Returns200WithTheCatalog()
    {
        // Public endpoint: the catalog contains no personal data.
        var response = await _client.GetAsync("/api/categories", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var categories = await response.Content.ReadFromJsonAsync<List<CategoryResponse>>(Ct);
        Assert.NotNull(categories);
        Assert.Contains(categories, category => category.Id == InMemoryCategoryRepository.Food.Id && category.Name == "Food");
    }
}
