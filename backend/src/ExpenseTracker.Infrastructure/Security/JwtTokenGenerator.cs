using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Domain.Users;
using Microsoft.Extensions.Options;

namespace ExpenseTracker.Infrastructure.Security;

/// <summary>Issues HMAC-SHA256 signed JWT access tokens.</summary>
// Red phase stub: implemented in the next commit.
#pragma warning disable CS9113
public sealed class JwtTokenGenerator(IOptions<JwtOptions> options, TimeProvider timeProvider) : ITokenGenerator
#pragma warning restore CS9113
{
    public AccessToken Generate(User user) => throw new NotImplementedException();
}
