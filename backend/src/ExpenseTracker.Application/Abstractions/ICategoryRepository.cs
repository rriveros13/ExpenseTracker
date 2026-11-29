using ExpenseTracker.Domain.Categories;

namespace ExpenseTracker.Application.Abstractions;

/// <summary>Read-only access to the category catalog.</summary>
public interface ICategoryRepository
{
    /// <summary>All categories, sorted by name. The catalog is small, so it is always read whole.</summary>
    Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken);
}
