using ExpenseTracker.Application.Abstractions;

namespace ExpenseTracker.Infrastructure.Security;

/// <summary>Adapter over ASP.NET Core Identity's PBKDF2 password hasher (only the hasher; no Identity stores, no EF).</summary>
// Red phase stub: implemented in the next commit.
public sealed class IdentityPasswordHasher : IPasswordHasher
{
    public string Hash(string password) => throw new NotImplementedException();

    public bool Verify(string passwordHash, string password) => throw new NotImplementedException();
}
