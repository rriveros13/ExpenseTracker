using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Application.Tests.Fakes;

/// <summary>In-memory stand-in for the PostgreSQL repository. Mirrors its unique-email behavior.</summary>
internal sealed class InMemoryUserRepository : IUserRepository
{
    private readonly List<User> _users = [];

    public IReadOnlyList<User> Users => _users;

    public void Add(User user) => _users.Add(user);

    public Task<bool> TryAddAsync(User user, CancellationToken cancellationToken)
    {
        if (_users.Any(existing => existing.Email == user.Email))
        {
            return Task.FromResult(false);
        }

        _users.Add(user);
        return Task.FromResult(true);
    }

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        Task.FromResult(_users.SingleOrDefault(user => user.Email == normalizedEmail));

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_users.SingleOrDefault(user => user.Id == id));
}
