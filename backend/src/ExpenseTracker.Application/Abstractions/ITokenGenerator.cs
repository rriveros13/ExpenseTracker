using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Application.Abstractions;

/// <summary>Issues access tokens for authenticated users. Implemented in Infrastructure.</summary>
public interface ITokenGenerator
{
    AccessToken Generate(User user);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
