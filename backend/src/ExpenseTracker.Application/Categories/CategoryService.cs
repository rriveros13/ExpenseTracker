using ExpenseTracker.Application.Abstractions;

namespace ExpenseTracker.Application.Categories;

// Red phase stub: dependencies are not used yet; implemented in the next commit.
#pragma warning disable CS9113
public sealed class CategoryService(ICategoryRepository categories)
#pragma warning restore CS9113
{
    public Task<IReadOnlyList<CategoryResponse>> ListAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
