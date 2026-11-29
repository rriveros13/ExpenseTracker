using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Domain.Categories;
using Npgsql;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>PostgreSQL implementation of <see cref="ICategoryRepository"/>.</summary>
// Red phase stub: implemented in the next commit.
#pragma warning disable CS9113
public sealed class CategoryRepository(NpgsqlDataSource dataSource) : ICategoryRepository
#pragma warning restore CS9113
{
    public Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
