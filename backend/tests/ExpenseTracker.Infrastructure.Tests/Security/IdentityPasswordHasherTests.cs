using ExpenseTracker.Infrastructure.Security;

namespace ExpenseTracker.Infrastructure.Tests.Security;

public class IdentityPasswordHasherTests
{
    private readonly IdentityPasswordHasher _hasher = new();

    [Fact]
    public void Hash_ReturnsValueDifferentFromPassword()
    {
        var hash = _hasher.Hash("S3cure-pass");

        Assert.False(string.IsNullOrWhiteSpace(hash));
        Assert.NotEqual("S3cure-pass", hash);
    }

    [Fact]
    public void Hash_SamePasswordTwice_ProducesDifferentHashes()
    {
        // A random salt per hash means equal passwords never share a stored hash.
        Assert.NotEqual(_hasher.Hash("S3cure-pass"), _hasher.Hash("S3cure-pass"));
    }

    [Fact]
    public void Verify_WithCorrectPassword_ReturnsTrue()
    {
        var hash = _hasher.Hash("S3cure-pass");

        Assert.True(_hasher.Verify(hash, "S3cure-pass"));
    }

    [Fact]
    public void Verify_WithWrongPassword_ReturnsFalse()
    {
        var hash = _hasher.Hash("S3cure-pass");

        Assert.False(_hasher.Verify(hash, "wrong-password"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-valid-hash")]
    public void Verify_WithMalformedHash_ReturnsFalse(string malformedHash)
    {
        Assert.False(_hasher.Verify(malformedHash, "S3cure-pass"));
    }
}
