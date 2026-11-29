using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Application.Common;
using ExpenseTracker.Domain.Expenses;

namespace ExpenseTracker.Application.Tests.Fakes;

/// <summary>
/// In-memory stand-in for the PostgreSQL repository, with the same owner scoping and ordering.
/// It stores and returns copies, so a service that forgets to call UpdateAsync is caught by the tests.
/// </summary>
internal sealed class InMemoryExpenseRepository : IExpenseRepository
{
    private readonly List<Expense> _expenses = [];

    public IReadOnlyList<Expense> Stored => _expenses.Select(Copy).ToList();

    public void Add(Expense expense) => _expenses.Add(Copy(expense));

    public Task AddAsync(Expense expense, CancellationToken cancellationToken)
    {
        Add(expense);
        return Task.CompletedTask;
    }

    public Task<Expense?> GetByIdAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var found = _expenses.SingleOrDefault(expense => expense.Id == id && expense.UserId == ownerId);
        return Task.FromResult(found is null ? null : Copy(found));
    }

    public Task<PagedList<Expense>> ListAsync(Guid ownerId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var owned = _expenses
            .Where(expense => expense.UserId == ownerId)
            .OrderByDescending(expense => expense.ExpenseDate)
            .ThenByDescending(expense => expense.CreatedAt)
            .ThenByDescending(expense => expense.Id)
            .ToList();

        var items = owned.Skip((page - 1) * pageSize).Take(pageSize).Select(Copy).ToList();
        return Task.FromResult(new PagedList<Expense>(items, page, pageSize, owned.Count));
    }

    public Task<bool> UpdateAsync(Expense expense, CancellationToken cancellationToken)
    {
        var index = _expenses.FindIndex(stored => stored.Id == expense.Id && stored.UserId == expense.UserId);
        if (index < 0)
        {
            return Task.FromResult(false);
        }

        _expenses[index] = Copy(expense);
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        Task.FromResult(_expenses.RemoveAll(expense => expense.Id == id && expense.UserId == ownerId) == 1);

    private static Expense Copy(Expense expense) =>
        Expense.Restore(
            expense.Id,
            expense.UserId,
            expense.CategoryId,
            expense.Description,
            expense.Amount,
            expense.ExpenseDate,
            expense.CreatedAt,
            expense.UpdatedAt);
}
