using ExpenseTracker.Application.Abstractions;
using Microsoft.AspNetCore.Identity;

namespace ExpenseTracker.Infrastructure.Security;

/// <summary>Adapter over ASP.NET Core Identity's PBKDF2 password hasher (only the hasher; no Identity stores, no EF).</summary>
public sealed class IdentityPasswordHasher : IPasswordHasher
{
    // Identity's hasher is generic over a user type that its default algorithm never reads.
    // A placeholder keeps the Domain's User decoupled from Identity.
    private static readonly object Owner = new();

    private readonly PasswordHasher<object> _inner = new();

    public string Hash(string password) => _inner.HashPassword(Owner, password);

    public bool Verify(string passwordHash, string password)
    {
        try
        {
            // SuccessRehashNeeded still means the password is correct.
            return _inner.VerifyHashedPassword(Owner, passwordHash, password) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            // Not a hash this hasher produced: a failed check, not a crash during login.
            return false;
        }
    }
}
