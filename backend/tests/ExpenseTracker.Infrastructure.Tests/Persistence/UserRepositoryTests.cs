using ExpenseTracker.Domain.Users;
using ExpenseTracker.Infrastructure.Persistence;

namespace ExpenseTracker.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public class UserRepositoryTests(PostgresFixture database)
{
    // Whole seconds: PostgreSQL stores microseconds, so sub-microsecond ticks would not round-trip.
    private static readonly DateTimeOffset CreatedAt = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    private readonly UserRepository _repository = new(database.DataSource);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Each test uses its own email, so tests sharing the container never collide.
    private static User NewUser(string? email = null) =>
        User.Create(
            email ?? $"user-{Guid.NewGuid():N}@example.com",
            "Test User",
            "S3cure-pass",
            password => $"hashed:{password}",
            CreatedAt).Value;

    [Fact]
    public async Task TryAddAsync_WithNewUser_ReturnsTrueAndPersistsAllFields()
    {
        var user = NewUser();

        var added = await _repository.TryAddAsync(user, Ct);
        var stored = await _repository.GetByEmailAsync(user.Email, Ct);

        Assert.True(added);
        Assert.NotNull(stored);
        Assert.Equal(user.Id, stored.Id);
        Assert.Equal(user.Email, stored.Email);
        Assert.Equal(user.DisplayName, stored.DisplayName);
        Assert.Equal(user.PasswordHash, stored.PasswordHash);
        Assert.Equal(user.CreatedAt, stored.CreatedAt);
    }

    [Fact]
    public async Task TryAddAsync_WithEmailAlreadyStored_ReturnsFalseAndKeepsOriginal()
    {
        var original = NewUser();
        var duplicate = NewUser(original.Email);
        await _repository.TryAddAsync(original, Ct);

        var added = await _repository.TryAddAsync(duplicate, Ct);
        var stored = await _repository.GetByEmailAsync(original.Email, Ct);

        Assert.False(added);
        Assert.Equal(original.Id, stored?.Id);
    }

    [Fact]
    public async Task GetByIdAsync_WithExistingUser_ReturnsIt()
    {
        var user = NewUser();
        await _repository.TryAddAsync(user, Ct);

        var stored = await _repository.GetByIdAsync(user.Id, Ct);

        Assert.Equal(user.Email, stored?.Email);
    }

    [Fact]
    public async Task GetByIdAsync_WithUnknownId_ReturnsNull()
    {
        var stored = await _repository.GetByIdAsync(Guid.CreateVersion7(), Ct);

        Assert.Null(stored);
    }

    [Fact]
    public async Task GetByEmailAsync_WithUnknownEmail_ReturnsNull()
    {
        var stored = await _repository.GetByEmailAsync($"missing-{Guid.NewGuid():N}@example.com", Ct);

        Assert.Null(stored);
    }
}
