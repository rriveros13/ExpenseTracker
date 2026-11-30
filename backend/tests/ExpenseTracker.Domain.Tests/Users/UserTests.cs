using ExpenseTracker.Domain.Common;
using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Domain.Tests.Users;

public class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    private static string FakeHash(string password) => $"hashed:{password}";

    private static Result<User> CreateUser(
        string? email = "rodrigo@example.com",
        string? displayName = "Rodrigo",
        string? password = "S3cure-pass",
        Func<string, string>? hashPassword = null) =>
        User.Create(email, displayName, password, hashPassword ?? FakeHash, Now);

    [Fact]
    public void Create_WithValidData_ReturnsUser()
    {
        var result = CreateUser();

        Assert.True(result.IsSuccess);
        Assert.Equal("rodrigo@example.com", result.Value.Email);
        Assert.Equal("Rodrigo", result.Value.DisplayName);
        Assert.Equal(Now, result.Value.CreatedAt);
    }

    [Fact]
    public void Create_WithValidData_AssignsVersion7Id()
    {
        var result = CreateUser();

        Assert.Equal(7, result.Value.Id.Version);
    }

    [Fact]
    public void Create_WithMixedCaseAndSpacesInEmail_NormalizesIt()
    {
        var result = CreateUser(email: "  Rodrigo@Example.COM ");

        Assert.Equal("rodrigo@example.com", result.Value.Email);
    }

    [Fact]
    public void Create_WithSurroundingSpacesInDisplayName_TrimsIt()
    {
        var result = CreateUser(displayName: "  Rodrigo  ");

        Assert.Equal("Rodrigo", result.Value.DisplayName);
    }

    // PostgreSQL text cannot store U+0000, and no other control character belongs in a name or an email either.
    [Theory]
    [InlineData("Ana\u0000Demo")]
    [InlineData("Ana\u0007Demo")]
    [InlineData("Ana\nDemo")]
    public void Create_WithControlCharacterInDisplayName_ReturnsDisplayNameInvalid(string displayName)
    {
        var result = CreateUser(displayName: displayName);

        Assert.Equal(UserErrors.DisplayNameInvalid, Assert.Single(result.Errors));
    }

    [Theory]
    [InlineData("ana\u0000@example.com")]
    [InlineData("ana@exam\u0001ple.com")]
    public void Create_WithControlCharacterInEmail_ReturnsEmailInvalid(string email)
    {
        var result = CreateUser(email: email);

        Assert.Equal(UserErrors.EmailInvalid, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WithValidData_StoresHashedPasswordOnly()
    {
        var result = CreateUser(password: "S3cure-pass");

        Assert.Equal("hashed:S3cure-pass", result.Value.PasswordHash);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithMissingEmail_ReturnsEmailRequired(string? email)
    {
        var result = CreateUser(email: email);

        Assert.Equal(UserErrors.EmailRequired, Assert.Single(result.Errors));
    }

    [Theory]
    [InlineData("plainaddress")]
    [InlineData("user@example")]
    [InlineData("user name@example.com")]
    [InlineData("@example.com")]
    [InlineData("user@")]
    [InlineData("user@@example.com")]
    [InlineData("user@.com")]
    public void Create_WithInvalidEmailFormat_ReturnsEmailInvalid(string email)
    {
        var result = CreateUser(email: email);

        Assert.Equal(UserErrors.EmailInvalid, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WithEmailLongerThanMax_ReturnsEmailTooLong()
    {
        var email = new string('a', User.EmailMaxLength) + "@example.com";

        var result = CreateUser(email: email);

        Assert.Equal(UserErrors.EmailTooLong, Assert.Single(result.Errors));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithMissingDisplayName_ReturnsDisplayNameRequired(string? displayName)
    {
        var result = CreateUser(displayName: displayName);

        Assert.Equal(UserErrors.DisplayNameRequired, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WithDisplayNameLongerThanMax_ReturnsDisplayNameTooLong()
    {
        var result = CreateUser(displayName: new string('a', User.DisplayNameMaxLength + 1));

        Assert.Equal(UserErrors.DisplayNameTooLong, Assert.Single(result.Errors));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Create_WithMissingPassword_ReturnsPasswordRequired(string? password)
    {
        var result = CreateUser(password: password);

        Assert.Equal(UserErrors.PasswordRequired, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WithPasswordShorterThanMin_ReturnsPasswordTooShort()
    {
        var result = CreateUser(password: new string('a', User.PasswordMinLength - 1));

        Assert.Equal(UserErrors.PasswordTooShort, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WithPasswordLongerThanMax_ReturnsPasswordTooLong()
    {
        var result = CreateUser(password: new string('a', User.PasswordMaxLength + 1));

        Assert.Equal(UserErrors.PasswordTooLong, Assert.Single(result.Errors));
    }

    [Theory]
    [InlineData(User.PasswordMinLength)]
    [InlineData(User.PasswordMaxLength)]
    public void Create_WithPasswordAtLengthBoundary_Succeeds(int length)
    {
        var result = CreateUser(password: new string('a', length));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_WithSeveralInvalidFields_ReturnsAllErrors()
    {
        var result = CreateUser(email: "not-an-email", displayName: "", password: "short");

        Assert.Equal(3, result.Errors.Count);
        Assert.Contains(UserErrors.EmailInvalid, result.Errors);
        Assert.Contains(UserErrors.DisplayNameRequired, result.Errors);
        Assert.Contains(UserErrors.PasswordTooShort, result.Errors);
    }

    [Fact]
    public void Create_WithInvalidData_DoesNotHashPassword()
    {
        var hashWasCalled = false;

        var result = CreateUser(email: "", hashPassword: password =>
        {
            hashWasCalled = true;
            return password;
        });

        Assert.True(result.IsFailure);
        Assert.False(hashWasCalled);
    }
}
