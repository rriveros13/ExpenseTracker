using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Application.Common;
using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Application.Expenses;

// Red phase stub: dependencies are not used yet; implemented in the next commit.
#pragma warning disable CS9113
public sealed class ExpenseService(IExpenseRepository expenses, ICategoryRepository categories, TimeProvider timeProvider)
#pragma warning restore CS9113
{
    public Task<Result<ExpenseResponse>> CreateAsync(Guid userId, ExpenseRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<ExpenseResponse>> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<PagedList<ExpenseResponse>>> ListAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<ExpenseResponse>> UpdateAsync(Guid userId, Guid id, ExpenseRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
