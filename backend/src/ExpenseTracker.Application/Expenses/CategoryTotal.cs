namespace ExpenseTracker.Application.Expenses;

/// <summary>How much was spent in one category during a period, and in how many expenses.</summary>
public sealed record CategoryTotal(Guid CategoryId, string CategoryName, decimal Total, int Count);
