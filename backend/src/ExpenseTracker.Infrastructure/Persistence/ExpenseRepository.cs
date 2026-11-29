using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Application.Common;
using ExpenseTracker.Domain.Expenses;
using Npgsql;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>PostgreSQL implementation of <see cref="IExpenseRepository"/>. Every statement filters by owner.</summary>
// Red phase stub: implemented in the next commit.
#pragma warning disable CS9113
public sealed class ExpenseRepository(NpgsqlDataSource dataSource) : IExpenseRepository
#pragma warning restore CS9113
{
    public Task AddAsync(Expense expense, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Expense?> GetByIdAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<PagedList<Expense>> ListAsync(Guid ownerId, int page, int pageSize, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<bool> UpdateAsync(Expense expense, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<bool> DeleteAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
