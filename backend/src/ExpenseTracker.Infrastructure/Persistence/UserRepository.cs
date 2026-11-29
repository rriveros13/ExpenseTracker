using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Domain.Users;
using Npgsql;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>PostgreSQL implementation of <see cref="IUserRepository"/> using plain parameterized SQL.</summary>
// Red phase stub: implemented in the next commit.
#pragma warning disable CS9113
public sealed class UserRepository(NpgsqlDataSource dataSource) : IUserRepository
#pragma warning restore CS9113
{
    public Task<bool> TryAddAsync(User user, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
