using ExpenseTracker.Application.Users;

namespace ExpenseTracker.Application.Auth;

public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, UserResponse User);
