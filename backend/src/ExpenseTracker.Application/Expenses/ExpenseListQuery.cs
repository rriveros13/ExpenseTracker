using ExpenseTracker.Application.Common;

namespace ExpenseTracker.Application.Expenses;

/// <summary>Filters for the expense list. <see cref="Month"/> ("YYYY-MM") is optional.</summary>
public sealed record ExpenseListQuery(
    string? Month = null,
    int Page = Paging.DefaultPage,
    int PageSize = Paging.DefaultPageSize);
