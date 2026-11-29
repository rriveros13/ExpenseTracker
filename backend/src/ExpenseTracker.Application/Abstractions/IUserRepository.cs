using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Application.Abstractions;

/// <summary>Persistence port for users. Implemented in Infrastructure.</summary>
public interface IUserRepository
{
    /// <summary>
    /// Stores a new user. Returns <c>false</c> when the email is already taken; uniqueness is enforced by the store,
    /// so two concurrent registrations with the same email cannot both succeed.
    /// </summary>
    Task<bool> TryAddAsync(User user, CancellationToken cancellationToken);

    /// <summary>Finds a user by an already normalized (trimmed, lower-case) email.</summary>
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
