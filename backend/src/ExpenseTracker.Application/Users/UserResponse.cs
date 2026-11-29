using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Application.Users;

/// <summary>Public view of a user. Never exposes the password hash.</summary>
public sealed record UserResponse(Guid Id, string Email, string DisplayName, DateTimeOffset CreatedAt)
{
    public static UserResponse FromUser(User user) => new(user.Id, user.Email, user.DisplayName, user.CreatedAt);
}
