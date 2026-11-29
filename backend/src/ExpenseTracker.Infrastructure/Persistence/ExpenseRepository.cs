using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Application.Common;
using ExpenseTracker.Application.Expenses;
using ExpenseTracker.Domain.Expenses;
using Npgsql;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>
/// PostgreSQL implementation of <see cref="IExpenseRepository"/>. Every statement filters by owner
/// (<c>user_id</c>), so another user's expense is invisible at the SQL level too, not only in the service.
/// </summary>
public sealed class ExpenseRepository(NpgsqlDataSource dataSource) : IExpenseRepository
{
    public async Task AddAsync(Expense expense, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(expense);

        const string sql = """
            INSERT INTO expenses (id, user_id, category_id, description, amount, expense_date, created_at, updated_at)
            VALUES (@id, @user_id, @category_id, @description, @amount, @expense_date, @created_at, @updated_at)
            """;

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", expense.Id);
        command.Parameters.AddWithValue("user_id", expense.UserId);
        command.Parameters.AddWithValue("category_id", expense.CategoryId);
        command.Parameters.AddWithValue("description", expense.Description);
        command.Parameters.AddWithValue("amount", expense.Amount);
        command.Parameters.AddWithValue("expense_date", expense.ExpenseDate);
        command.Parameters.AddWithValue("created_at", expense.CreatedAt);
        command.Parameters.AddWithValue("updated_at", expense.UpdatedAt);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<Expense?> GetByIdAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id, user_id, category_id, description, amount, expense_date, created_at, updated_at
            FROM expenses
            WHERE id = @id AND user_id = @user_id
            """;

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("user_id", ownerId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    // Red phase: the date range is accepted but not applied yet; implemented in F3.2.
    public async Task<PagedList<Expense>> ListAsync(
        Guid ownerId, DateRange range, int page, int pageSize, CancellationToken cancellationToken)
    {
        // id is the final tie-breaker so the order (and therefore paging) is stable.
        const string pageSql = """
            SELECT id, user_id, category_id, description, amount, expense_date, created_at, updated_at
            FROM expenses
            WHERE user_id = @user_id
            ORDER BY expense_date DESC, created_at DESC, id DESC
            LIMIT @limit OFFSET @offset
            """;

        const string countSql = "SELECT count(*) FROM expenses WHERE user_id = @user_id";

        var items = new List<Expense>();
        await using (var command = dataSource.CreateCommand(pageSql))
        {
            command.Parameters.AddWithValue("user_id", ownerId);
            command.Parameters.AddWithValue("limit", pageSize);
            command.Parameters.AddWithValue("offset", (long)(page - 1) * pageSize);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                items.Add(Map(reader));
            }
        }

        await using var countCommand = dataSource.CreateCommand(countSql);
        countCommand.Parameters.AddWithValue("user_id", ownerId);
        var totalCount = (long)(await countCommand.ExecuteScalarAsync(cancellationToken))!;

        return new PagedList<Expense>(items, page, pageSize, (int)totalCount);
    }

    // Red phase stub: implemented in F3.2.
    public Task<IReadOnlyList<CategoryTotal>> SummarizeAsync(
        Guid ownerId, DateRange range, CancellationToken cancellationToken) => throw new NotImplementedException();

    public async Task<bool> UpdateAsync(Expense expense, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(expense);

        const string sql = """
            UPDATE expenses
            SET category_id = @category_id,
                description = @description,
                amount = @amount,
                expense_date = @expense_date,
                updated_at = @updated_at
            WHERE id = @id AND user_id = @user_id
            """;

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", expense.Id);
        command.Parameters.AddWithValue("user_id", expense.UserId);
        command.Parameters.AddWithValue("category_id", expense.CategoryId);
        command.Parameters.AddWithValue("description", expense.Description);
        command.Parameters.AddWithValue("amount", expense.Amount);
        command.Parameters.AddWithValue("expense_date", expense.ExpenseDate);
        command.Parameters.AddWithValue("updated_at", expense.UpdatedAt);

        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<bool> DeleteAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        const string sql = "DELETE FROM expenses WHERE id = @id AND user_id = @user_id";

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("user_id", ownerId);

        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    // Column order matches the SELECT lists above.
    private static Expense Map(NpgsqlDataReader reader) =>
        Expense.Restore(
            id: reader.GetGuid(0),
            userId: reader.GetGuid(1),
            categoryId: reader.GetGuid(2),
            description: reader.GetString(3),
            amount: reader.GetDecimal(4),
            expenseDate: reader.GetFieldValue<DateOnly>(5),
            createdAt: reader.GetFieldValue<DateTimeOffset>(6),
            updatedAt: reader.GetFieldValue<DateTimeOffset>(7));
}
