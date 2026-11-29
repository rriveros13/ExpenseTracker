using System.Text;
using ExpenseTracker.Domain.Users;
using ExpenseTracker.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ExpenseTracker.Infrastructure.Tests.Security;

public class JwtTokenGeneratorTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    private static readonly JwtOptions Settings = new()
    {
        Issuer = "expense-tracker-tests",
        Audience = "expense-tracker-tests-clients",
        SigningKey = "test-only-signing-key-with-more-than-32-bytes",
        ExpirationMinutes = 60,
    };

    private readonly JwtTokenGenerator _generator = new(Options.Create(Settings), new FakeTimeProvider(Now));

    private static User SampleUser() =>
        User.Create("rodrigo@example.com", "Rodrigo", "S3cure-pass", password => $"hashed:{password}", Now).Value;

    [Fact]
    public void Generate_SetsExpirationFromConfiguredMinutes()
    {
        var token = _generator.Generate(SampleUser());

        Assert.Equal(Now.AddMinutes(60), token.ExpiresAt);
        Assert.Equal(Now.AddMinutes(60).UtcDateTime, new JsonWebToken(token.Value).ValidTo);
    }

    [Fact]
    public void Generate_IncludesUserIdEmailAndNameClaims()
    {
        var user = SampleUser();

        var jwt = new JsonWebToken(_generator.Generate(user).Value);

        Assert.Equal(user.Id.ToString(), jwt.Subject);
        Assert.Equal(user.Email, jwt.GetClaim(JwtRegisteredClaimNames.Email).Value);
        Assert.Equal(user.DisplayName, jwt.GetClaim(JwtRegisteredClaimNames.Name).Value);
        Assert.Equal(Settings.Issuer, jwt.Issuer);
        Assert.Equal(Settings.Audience, Assert.Single(jwt.Audiences));
    }

    [Fact]
    public async Task Generate_ProducesTokenThatValidatesWithConfiguredKey()
    {
        var token = _generator.Generate(SampleUser());

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Value, ValidationParameters(Settings.SigningKey));

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Generate_ProducesTokenThatFailsWithAnotherKey()
    {
        var token = _generator.Generate(SampleUser());

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            token.Value,
            ValidationParameters("a-completely-different-signing-key-of-32+-bytes"));

        Assert.False(result.IsValid);
    }

    // Lifetime is not validated here: the fake clock is fixed, the validator uses the real clock.
    private static TokenValidationParameters ValidationParameters(string signingKey) => new()
    {
        ValidIssuer = Settings.Issuer,
        ValidAudience = Settings.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
        ValidateLifetime = false,
    };
}
