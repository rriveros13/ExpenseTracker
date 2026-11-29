namespace ExpenseTracker.Application.Expenses;

/// <summary>
/// Body for creating an expense and for replacing one (PUT). Values are nullable because they come straight
/// from the request; the Domain reports which ones are missing.
/// </summary>
public sealed record ExpenseRequest(Guid? CategoryId, string? Description, decimal? Amount, DateOnly? ExpenseDate);
