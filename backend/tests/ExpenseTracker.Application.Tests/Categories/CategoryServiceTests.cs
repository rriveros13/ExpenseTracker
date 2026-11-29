using ExpenseTracker.Application.Categories;
using ExpenseTracker.Application.Tests.Fakes;

namespace ExpenseTracker.Application.Tests.Categories;

public class CategoryServiceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ListAsync_ReturnsEveryCategoryWithIdAndName()
    {
        var service = new CategoryService(new InMemoryCategoryRepository());

        var categories = await service.ListAsync(Ct);

        Assert.Equal(3, categories.Count);
        Assert.Contains(
            new CategoryResponse(InMemoryCategoryRepository.Food.Id, InMemoryCategoryRepository.Food.Name),
            categories);
    }
}
