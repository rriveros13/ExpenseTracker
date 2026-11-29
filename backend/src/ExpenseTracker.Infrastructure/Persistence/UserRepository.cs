using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Domain.Users;
using Npgsql;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>PostgreSQL implementation of <see cref="IUserRepository"/> using plain parameterized SQL.</summary>
public sealed class UserRepository(NpgsqlDataSource dataSource) : IUserRepository
{
    public async Task<bool> TryAddAsync(User user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);

        // ON CONFLICT turns a duplicate email into "0 rows inserted" instead of an exception.
        // The unique constraint decides, so two concurrent registrations cannot both succeed.
        const string sql = """
            INSERT INTO users (id, email, display_name, password_hash, created_at)
            VALUES (@id, @email, @display_name, @password_hash, @created_at)
            ON CONFLICT (email) DO NOTHING
            """;

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", user.Id);
        command.Parameters.AddWithValue("email", user.Email);
        command.Parameters.AddWithValue("display_name", user.DisplayName);
        command.Parameters.AddWithValue("password_hash", user.PasswordHash);
        command.Parameters.AddWithValue("created_at", user.CreatedAt);

        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id, email, display_name, password_hash, created_at
            FROM users
            WHERE email = @email
            """;

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("email", normalizedEmail);

        return await ReadSingleOrDefaultAsync(command, cancellationToken);
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id, email, display_name, password_hash, created_at
            FROM users
            WHERE id = @id
            """;

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);

        return await ReadSingleOrDefaultAsync(command, cancellationToken);
    }

    // Column order matches the SELECT lists above.
    private static async Task<User?> ReadSingleOrDefaultAsync(NpgsqlCommand command, CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return User.Restore(
            id: reader.GetGuid(0),
            email: reader.GetString(1),
            displayName: reader.GetString(2),
            passwordHash: reader.GetString(3),
            createdAt: reader.GetFieldValue<DateTimeOffset>(4));
    }
}
