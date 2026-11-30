using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Domain.Users;

/// <summary>Errors related to users. Validation field names match the API request body.</summary>
public static class UserErrors
{
    public static readonly Error NotFound =
        Error.NotFound("users.not_found", "User was not found.");

    public static readonly Error EmailAlreadyInUse =
        Error.Conflict("users.email.already_in_use", "Email is already registered.");

    public static readonly Error EmailRequired =
        Error.Validation("email", "users.email.required", "Email is required.");

    public static readonly Error EmailInvalid =
        Error.Validation("email", "users.email.invalid", "Email format is invalid.");

    public static readonly Error EmailTooLong =
        Error.Validation("email", "users.email.too_long", $"Email must be at most {User.EmailMaxLength} characters.");

    public static readonly Error DisplayNameRequired =
        Error.Validation("displayName", "users.display_name.required", "Display name is required.");

    public static readonly Error DisplayNameTooLong =
        Error.Validation("displayName", "users.display_name.too_long", $"Display name must be at most {User.DisplayNameMaxLength} characters.");

    public static readonly Error DisplayNameInvalid =
        Error.Validation("displayName", "users.display_name.invalid", "Display name cannot contain control characters.");

    public static readonly Error PasswordRequired =
        Error.Validation("password", "users.password.required", "Password is required.");

    public static readonly Error PasswordTooShort =
        Error.Validation("password", "users.password.too_short", $"Password must be at least {User.PasswordMinLength} characters.");

    public static readonly Error PasswordTooLong =
        Error.Validation("password", "users.password.too_long", $"Password must be at most {User.PasswordMaxLength} characters.");
}
