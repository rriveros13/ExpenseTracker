namespace ExpenseTracker.Application.Abstractions;

/// <summary>Password hashing port. Implemented in Infrastructure.</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string passwordHash, string password);
}
