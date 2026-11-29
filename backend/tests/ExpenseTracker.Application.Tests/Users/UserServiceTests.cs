using ExpenseTracker.Application.Tests.Fakes;
using ExpenseTracker.Application.Users;
using ExpenseTracker.Domain.Common;
using ExpenseTracker.Domain.Users;
using Microsoft.Extensions.Time.Testing;

namespace ExpenseTracker.Application.Tests.Users;

public class UserServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    private readonly InMemoryUserRepository _users = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly UserService _service;

    public UserServiceTests()
    {
        _service = new UserService(_users, _hasher, new FakeTimeProvider(Now));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static RegisterUserRequest ValidRequest(string email = "rodrigo@example.com") =>
        new(email, "Rodrigo", "S3cure-pass");

    [Fact]
    public async Task RegisterAsync_WithValidData_StoresUserAndReturnsIt()
    {
        var result = await _service.RegisterAsync(ValidRequest("  Rodrigo@Example.com "), Ct);

        Assert.True(result.IsSuccess);
        var stored = Assert.Single(_users.Users);
        Assert.Equal(stored.Id, result.Value.Id);
        Assert.Equal("rodrigo@example.com", result.Value.Email);
        Assert.Equal("Rodrigo", result.Value.DisplayName);
        Assert.Equal(Now, result.Value.CreatedAt);
    }

    [Fact]
    public async Task RegisterAsync_WithValidData_StoresHashedPassword()
    {
        await _service.RegisterAsync(ValidRequest(), Ct);

        Assert.Equal("hashed:S3cure-pass", Assert.Single(_users.Users).PasswordHash);
    }

    [Fact]
    public async Task RegisterAsync_WithInvalidData_ReturnsValidationErrorsAndStoresNothing()
    {
        var result = await _service.RegisterAsync(new RegisterUserRequest("not-an-email", "", "short"), Ct);

        Assert.True(result.IsFailure);
        Assert.Equal(3, result.Errors.Count);
        Assert.All(result.Errors, error => Assert.Equal(ErrorType.Validation, error.Type));
        Assert.Empty(_users.Users);
    }

    [Fact]
    public async Task RegisterAsync_WithEmailAlreadyInUse_ReturnsConflict()
    {
        await _service.RegisterAsync(ValidRequest("rodrigo@example.com"), Ct);

        var result = await _service.RegisterAsync(ValidRequest("RODRIGO@example.com"), Ct);

        Assert.Equal(UserErrors.EmailAlreadyInUse, Assert.Single(result.Errors));
        Assert.Single(_users.Users);
    }

    [Fact]
    public async Task GetByIdAsync_WithExistingUser_ReturnsIt()
    {
        var registered = await _service.RegisterAsync(ValidRequest(), Ct);

        var result = await _service.GetByIdAsync(registered.Value.Id, Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(registered.Value, result.Value);
    }

    [Fact]
    public async Task GetByIdAsync_WithUnknownId_ReturnsNotFound()
    {
        var result = await _service.GetByIdAsync(Guid.CreateVersion7(), Ct);

        Assert.Equal(UserErrors.NotFound, Assert.Single(result.Errors));
    }
}
