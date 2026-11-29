using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Domain.Categories;
using Npgsql;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>PostgreSQL implementation of <see cref="ICategoryRepository"/>.</summary>
public sealed class CategoryRepository(NpgsqlDataSource dataSource) : ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken)
    {
        const string sql = "SELECT id, name FROM categories ORDER BY name";

        await using var command = dataSource.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var categories = new List<Category>();
        while (await reader.ReadAsync(cancellationToken))
        {
            categories.Add(new Category(reader.GetGuid(0), reader.GetString(1)));
        }

        return categories;
    }
}
