namespace ExpenseTracker.Application.Expenses;

/// <summary>Monthly summary: overall total plus a breakdown per category, largest first.</summary>
public sealed record ExpenseSummaryResponse(
    string Month,
    decimal Total,
    int Count,
    IReadOnlyList<CategoryTotal> ByCategory);
