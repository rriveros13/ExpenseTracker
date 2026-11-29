using ExpenseTracker.Application.Auth;
using ExpenseTracker.Application.Tests.Fakes;
using ExpenseTracker.Domain.Common;
using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Application.Tests.Auth;

public class AuthServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset TokenExpiresAt = Now.AddMinutes(60);

    private readonly InMemoryUserRepository _users = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _service = new AuthService(_users, _hasher, new FakeTokenGenerator(TokenExpiresAt));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private User SeedUser(string email = "rodrigo@example.com", string password = "S3cure-pass")
    {
        var user = User.Create(email, "Rodrigo", password, _hasher.Hash, Now).Value;
        _users.Add(user);
        return user;
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsTokenAndUser()
    {
        var user = SeedUser();

        var result = await _service.LoginAsync(new LoginRequest("rodrigo@example.com", "S3cure-pass"), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal($"token-for-{user.Id}", result.Value.AccessToken);
        Assert.Equal(TokenExpiresAt, result.Value.ExpiresAt);
        Assert.Equal(user.Id, result.Value.User.Id);
    }

    [Fact]
    public async Task LoginAsync_WithEmailInDifferentCaseAndSpaces_Succeeds()
    {
        SeedUser("rodrigo@example.com");

        var result = await _service.LoginAsync(new LoginRequest("  Rodrigo@EXAMPLE.com ", "S3cure-pass"), Ct);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ReturnsInvalidCredentials()
    {
        SeedUser();

        var result = await _service.LoginAsync(new LoginRequest("rodrigo@example.com", "wrong-password"), Ct);

        Assert.Equal(AuthErrors.InvalidCredentials, Assert.Single(result.Errors));
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ReturnsSameInvalidCredentialsError()
    {
        SeedUser();

        var result = await _service.LoginAsync(new LoginRequest("someone-else@example.com", "S3cure-pass"), Ct);

        Assert.Equal(AuthErrors.InvalidCredentials, Assert.Single(result.Errors));
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_StillRunsPasswordHashing()
    {
        // Doing the same expensive work as a real check keeps response times similar,
        // so timing cannot reveal whether an email is registered.
        var hashCallsBefore = _hasher.HashCalls;

        await _service.LoginAsync(new LoginRequest("unknown@example.com", "S3cure-pass"), Ct);

        Assert.Equal(hashCallsBefore + 1, _hasher.HashCalls);
    }

    [Theory]
    [InlineData(null, "S3cure-pass", "email")]
    [InlineData("   ", "S3cure-pass", "email")]
    [InlineData("rodrigo@example.com", null, "password")]
    [InlineData("rodrigo@example.com", "", "password")]
    public async Task LoginAsync_WithMissingField_ReturnsValidationError(string? email, string? password, string field)
    {
        var result = await _service.LoginAsync(new LoginRequest(email, password), Ct);

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(field, error.Field);
    }
}
