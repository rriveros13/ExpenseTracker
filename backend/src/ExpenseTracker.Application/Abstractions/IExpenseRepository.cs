using ExpenseTracker.Application.Common;
using ExpenseTracker.Domain.Expenses;

namespace ExpenseTracker.Application.Abstractions;

/// <summary>
/// Persistence port for expenses. Every read and write is scoped to an owner, so another user's
/// expense behaves exactly like one that does not exist.
/// </summary>
public interface IExpenseRepository
{
    Task AddAsync(Expense expense, CancellationToken cancellationToken);

    Task<Expense?> GetByIdAsync(Guid id, Guid ownerId, CancellationToken cancellationToken);

    /// <summary>Owner's expenses, newest expense date first.</summary>
    Task<PagedList<Expense>> ListAsync(Guid ownerId, int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>Saves the changes. Returns <c>false</c> when no expense with that id belongs to its owner.</summary>
    Task<bool> UpdateAsync(Expense expense, CancellationToken cancellationToken);

    /// <summary>Returns <c>false</c> when no expense with that id belongs to the owner.</summary>
    Task<bool> DeleteAsync(Guid id, Guid ownerId, CancellationToken cancellationToken);
}
