using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Application.Auth;

public static class AuthErrors
{
    /// <summary>Same error for an unknown email and a wrong password, so callers cannot discover registered emails.</summary>
    public static readonly Error InvalidCredentials =
        Error.Unauthorized("auth.invalid_credentials", "Invalid email or password.");
}
