using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Domain.Categories;

namespace ExpenseTracker.Application.Tests.Fakes;

internal sealed class InMemoryCategoryRepository : ICategoryRepository
{
    public static readonly Category Food = new(Guid.CreateVersion7(), "Food");
    public static readonly Category Transport = new(Guid.CreateVersion7(), "Transport");
    public static readonly Category Health = new(Guid.CreateVersion7(), "Health");

    private static readonly IReadOnlyList<Category> All = [Food, Health, Transport];

    public Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken) => Task.FromResult(All);
}
