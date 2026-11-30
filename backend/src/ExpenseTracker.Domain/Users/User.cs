using System.Text.RegularExpressions;
using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Domain.Users;

public sealed partial class User
{
    public const int EmailMaxLength = 254;
    public const int DisplayNameMaxLength = 100;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;

    private User(Guid id, string email, string displayName, string passwordHash, DateTimeOffset createdAt)
    {
        Id = id;
        Email = email;
        DisplayName = displayName;
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
    }

    public Guid Id { get; }

    public string Email { get; }

    public string DisplayName { get; }

    public string PasswordHash { get; }

    public DateTimeOffset CreatedAt { get; }

    /// <summary>
    /// Validates the registration data and creates a user. The password is hashed only when every rule passes,
    /// so a <see cref="User"/> never holds a plain-text password.
    /// </summary>
    public static Result<User> Create(
        string? email,
        string? displayName,
        string? password,
        Func<string, string> hashPassword,
        DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(hashPassword);

        var normalizedEmail = NormalizeEmail(email);
        var trimmedDisplayName = displayName?.Trim() ?? string.Empty;

        var errors = new[]
            {
                ValidateEmail(normalizedEmail),
                ValidateDisplayName(trimmedDisplayName),
                ValidatePassword(password),
            }
            .OfType<Error>()
            .ToArray();

        if (errors.Length > 0)
        {
            return Result<User>.Failure(errors);
        }

        return new User(
            Guid.CreateVersion7(createdAt),
            normalizedEmail,
            trimmedDisplayName,
            hashPassword(password!),
            createdAt);
    }

    /// <summary>
    /// Rebuilds a user that was already validated and stored. Used by persistence only; it does not re-validate.
    /// </summary>
    public static User Restore(Guid id, string email, string displayName, string passwordHash, DateTimeOffset createdAt) =>
        new(id, email, displayName, passwordHash, createdAt);

    /// <summary>Canonical form used to store and look up emails: trimmed and lower-case.</summary>
    public static string NormalizeEmail(string? email) => email?.Trim().ToLowerInvariant() ?? string.Empty;

    private static Error? ValidateEmail(string email)
    {
        if (email.Length == 0)
        {
            return UserErrors.EmailRequired;
        }

        // Length is checked before the pattern so the regex only ever runs on short inputs.
        if (email.Length > EmailMaxLength)
        {
            return UserErrors.EmailTooLong;
        }

        return EmailPattern().IsMatch(email) ? null : UserErrors.EmailInvalid;
    }

    private static Error? ValidateDisplayName(string displayName)
    {
        if (displayName.Length == 0)
        {
            return UserErrors.DisplayNameRequired;
        }

        if (displayName.Length > DisplayNameMaxLength)
        {
            return UserErrors.DisplayNameTooLong;
        }

        // Control characters have no place in a name, and PostgreSQL text cannot even store U+0000.
        return displayName.Any(char.IsControl) ? UserErrors.DisplayNameInvalid : null;
    }

    private static Error? ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return UserErrors.PasswordRequired;
        }

        if (password.Length < PasswordMinLength)
        {
            return UserErrors.PasswordTooShort;
        }

        return password.Length > PasswordMaxLength ? UserErrors.PasswordTooLong : null;
    }

    // Pragmatic format check: something@something.something, a single '@', no spaces and no control characters
    // (\p{Cc}, which includes U+0000: PostgreSQL text cannot store it).
    [GeneratedRegex(@"^[^@\s\p{Cc}]+@[^@\s\p{Cc}]+\.[^@\s\p{Cc}]+$")]
    private static partial Regex EmailPattern();
}
