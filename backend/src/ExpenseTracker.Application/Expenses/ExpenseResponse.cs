namespace ExpenseTracker.Application.Expenses;

public sealed record ExpenseResponse(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string Description,
    decimal Amount,
    DateOnly ExpenseDate,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
