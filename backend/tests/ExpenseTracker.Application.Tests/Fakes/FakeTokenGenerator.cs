using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Application.Tests.Fakes;

internal sealed class FakeTokenGenerator(DateTimeOffset expiresAt) : ITokenGenerator
{
    public AccessToken Generate(User user) => new($"token-for-{user.Id}", expiresAt);
}
