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

        // No month means no date filter. Month and paging problems are reported together.
        var range = DateRange.All;
        var errors = Paging.Validate(query.Page, query.PageSize).ToList();

        if (query.Month is not null)
        {
            if (MonthPeriod.TryParse(query.Month, out var month))
            {
                range = month.ToDateRange();
            }
            else
            {
                errors.Insert(0, MonthPeriod.InvalidFormat);
            }
        }

        if (errors.Count > 0)
        {
            return Result<PagedList<ExpenseResponse>>.Failure(errors);
        }

        var found = await expenses.ListAsync(userId, range, query.Page, query.PageSize, cancellationToken);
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

    /// <summary>Totals for one month (the current UTC month when none is given), overall and per category.</summary>
    public async Task<Result<ExpenseSummaryResponse>> GetSummaryAsync(
        Guid userId, string? month, CancellationToken cancellationToken)
    {
        MonthPeriod period;
        if (month is null)
        {
            period = MonthPeriod.FromDate(DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime));
        }
        else if (!MonthPeriod.TryParse(month, out period))
        {
            return MonthPeriod.InvalidFormat;
        }

        var byCategory = await expenses.SummarizeAsync(userId, period.ToDateRange(), cancellationToken);

        return new ExpenseSummaryResponse(
            period.ToString(),
            byCategory.Sum(category => category.Total),
            byCategory.Sum(category => category.Count),
            byCategory);
    }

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
