using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Application.Common;
using ExpenseTracker.Domain.Common;
using ExpenseTracker.Domain.Expenses;

namespace ExpenseTracker.Application.Expenses;

/// <summary>Expense use cases. Every operation is scoped to the calling user.</summary>
public sealed class ExpenseService(IExpenseRepository expenses, ICategoryRepository categories, TimeProvider timeProvider)
{
    // Only reachable if a category row disappeared; the foreign key normally prevents it.
    private const string UnknownCategoryName = "Unknown";

    public async Task<Result<ExpenseResponse>> CreateAsync(Guid userId, ExpenseRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var categoryNames = await LoadCategoryNamesAsync(cancellationToken);
        var created = Expense.Create(
            userId,
            request.CategoryId,
            request.Description,
            request.Amount,
            request.ExpenseDate,
            timeProvider.GetUtcNow());

        var errors = CollectErrors(created, request.CategoryId, categoryNames);
        if (errors.Count > 0)
        {
            return Result<ExpenseResponse>.Failure(errors);
        }

        await expenses.AddAsync(created.Value, cancellationToken);
        return ToResponse(created.Value, categoryNames);
    }

    public async Task<Result<ExpenseResponse>> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var expense = await expenses.GetByIdAsync(id, userId, cancellationToken);
        if (expense is null)
        {
            return ExpenseErrors.NotFound;
        }

        return ToResponse(expense, await LoadCategoryNamesAsync(cancellationToken));
    }

    public async Task<Result<PagedList<ExpenseResponse>>> ListAsync(
        Guid userId, ExpenseListQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var pagingErrors = Paging.Validate(query.Page, query.PageSize);
        if (pagingErrors.Length > 0)
        {
            return Result<PagedList<ExpenseResponse>>.Failure(pagingErrors);
        }

        // Red phase: the month filter is not applied yet; implemented in the next commit.
        var found = await expenses.ListAsync(userId, DateRange.All, query.Page, query.PageSize, cancellationToken);
        var categoryNames = await LoadCategoryNamesAsync(cancellationToken);

        return new PagedList<ExpenseResponse>(
            found.Items.Select(expense => ToResponse(expense, categoryNames)).ToList(),
            found.Page,
            found.PageSize,
            found.TotalCount);
    }

    public async Task<Result<ExpenseResponse>> UpdateAsync(
        Guid userId, Guid id, ExpenseRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var expense = await expenses.GetByIdAsync(id, userId, cancellationToken);
        if (expense is null)
        {
            return ExpenseErrors.NotFound;
        }

        var categoryNames = await LoadCategoryNamesAsync(cancellationToken);
        var updated = expense.Update(
            request.CategoryId,
            request.Description,
            request.Amount,
            request.ExpenseDate,
            timeProvider.GetUtcNow());

        // The loaded expense is a copy for this request only: on failure nothing is saved.
        var errors = CollectErrors(updated, request.CategoryId, categoryNames);
        if (errors.Count > 0)
        {
            return Result<ExpenseResponse>.Failure(errors);
        }

        // False only if the expense was deleted between the read and the write.
        if (!await expenses.UpdateAsync(expense, cancellationToken))
        {
            return ExpenseErrors.NotFound;
        }

        return ToResponse(expense, categoryNames);
    }

    // Red phase stub: implemented in the next commit.
    public Task<Result<ExpenseSummaryResponse>> GetSummaryAsync(
        Guid userId, string? month, CancellationToken cancellationToken) => throw new NotImplementedException();

    public async Task<Result> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        await expenses.DeleteAsync(id, userId, cancellationToken)
            ? Result.Success()
            : Result.Failure(ExpenseErrors.NotFound);

    private async Task<Dictionary<Guid, string>> LoadCategoryNamesAsync(CancellationToken cancellationToken)
    {
        var all = await categories.ListAsync(cancellationToken);
        return all.ToDictionary(category => category.Id, category => category.Name);
    }

    /// <summary>Domain validation errors plus "unknown category", so the client gets every problem at once.</summary>
    private static List<Error> CollectErrors(
        Result domainResult, Guid? categoryId, IReadOnlyDictionary<Guid, string> categoryNames)
    {
        var errors = domainResult.Errors.ToList();

        if (categoryId is { } id && id != Guid.Empty && !categoryNames.ContainsKey(id))
        {
            errors.Add(ExpenseErrors.CategoryNotFound);
        }

        return errors;
    }

    private static ExpenseResponse ToResponse(Expense expense, IReadOnlyDictionary<Guid, string> categoryNames) =>
        new(
            expense.Id,
            expense.CategoryId,
            categoryNames.GetValueOrDefault(expense.CategoryId, UnknownCategoryName),
            expense.Description,
            expense.Amount,
            expense.ExpenseDate,
            expense.CreatedAt,
            expense.UpdatedAt);
}
