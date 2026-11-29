using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Domain.Users;

public sealed class User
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

    public static Result<User> Create(
        string? email,
        string? displayName,
        string? password,
        Func<string, string> hashPassword,
        DateTimeOffset createdAt) => throw new NotImplementedException();
}
