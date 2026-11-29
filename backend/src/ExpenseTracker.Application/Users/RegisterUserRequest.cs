namespace ExpenseTracker.Application.Users;

/// <summary>Input for creating an account. Values are nullable because they come straight from the request body.</summary>
public sealed record RegisterUserRequest(string? Email, string? DisplayName, string? Password);
