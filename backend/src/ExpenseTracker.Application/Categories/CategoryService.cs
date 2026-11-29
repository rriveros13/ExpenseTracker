using ExpenseTracker.Application.Abstractions;

namespace ExpenseTracker.Application.Categories;

public sealed class CategoryService(ICategoryRepository categories)
{
    public async Task<IReadOnlyList<CategoryResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await categories.ListAsync(cancellationToken);

        return all.Select(category => new CategoryResponse(category.Id, category.Name)).ToList();
    }
}
