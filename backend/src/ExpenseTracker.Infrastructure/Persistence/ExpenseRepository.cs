using System.Data;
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

    public async Task<PagedList<Expense>> ListAsync(
        Guid ownerId, DateRange range, int page, int pageSize, CancellationToken cancellationToken)
    {
        // Half-open range (>= from AND < to) keeps the last day of a month and can use ix_expenses_user_date.
        // id is the final tie-breaker so the order (and therefore paging) is stable.
        const string pageSql = """
            SELECT id, user_id, category_id, description, amount, expense_date, created_at, updated_at
            FROM expenses
            WHERE user_id = @user_id AND expense_date >= @from AND expense_date < @to
            ORDER BY expense_date DESC, created_at DESC, id DESC
            LIMIT @limit OFFSET @offset
            """;

        const string countSql = """
            SELECT count(*)
            FROM expenses
            WHERE user_id = @user_id AND expense_date >= @from AND expense_date < @to
            """;

        // Under the default READ COMMITTED each statement sees its own snapshot, so a write committed between the two
        // would make the total disagree with the page. REPEATABLE READ gives both statements the same snapshot; the
        // transaction only reads, so it can never fail with a serialization error.
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);

        var items = new List<Expense>();
        await using (var command = new NpgsqlCommand(pageSql, connection, transaction))
        {
            command.Parameters.AddWithValue("user_id", ownerId);
            command.Parameters.AddWithValue("from", range.From);
            command.Parameters.AddWithValue("to", range.ToExclusive);
            command.Parameters.AddWithValue("limit", pageSize);
            command.Parameters.AddWithValue("offset", (long)(page - 1) * pageSize);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                items.Add(Map(reader));
            }
        }

        await using var countCommand = new NpgsqlCommand(countSql, connection, transaction);
        countCommand.Parameters.AddWithValue("user_id", ownerId);
        countCommand.Parameters.AddWithValue("from", range.From);
        countCommand.Parameters.AddWithValue("to", range.ToExclusive);
        var totalCount = (long)(await countCommand.ExecuteScalarAsync(cancellationToken))!;

        await transaction.CommitAsync(cancellationToken);
        return new PagedList<Expense>(items, page, pageSize, (int)totalCount);
    }

    public async Task<IReadOnlyList<CategoryTotal>> SummarizeAsync(
        Guid ownerId, DateRange range, CancellationToken cancellationToken)
    {
        // Aggregation happens in the database: one row per category instead of loading every expense.
        const string sql = """
            SELECT c.id, c.name, SUM(e.amount) AS total, COUNT(*) AS expense_count
            FROM expenses e
            JOIN categories c ON c.id = e.category_id
            WHERE e.user_id = @user_id AND e.expense_date >= @from AND e.expense_date < @to
            GROUP BY c.id, c.name
            ORDER BY total DESC, c.name
            """;

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("user_id", ownerId);
        command.Parameters.AddWithValue("from", range.From);
        command.Parameters.AddWithValue("to", range.ToExclusive);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var totals = new List<CategoryTotal>();
        while (await reader.ReadAsync(cancellationToken))
        {
            totals.Add(new CategoryTotal(
                CategoryId: reader.GetGuid(0),
                CategoryName: reader.GetString(1),
                Total: reader.GetDecimal(2),
                Count: (int)reader.GetInt64(3)));
        }

        return totals;
    }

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
