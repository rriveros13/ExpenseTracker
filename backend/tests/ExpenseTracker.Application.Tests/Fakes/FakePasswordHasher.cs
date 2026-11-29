using ExpenseTracker.Application.Abstractions;

namespace ExpenseTracker.Application.Tests.Fakes;

/// <summary>Deterministic, readable hasher for tests. Counts calls so timing-related behavior can be asserted.</summary>
internal sealed class FakePasswordHasher : IPasswordHasher
{
    public int HashCalls { get; private set; }

    public int VerifyCalls { get; private set; }

    public string Hash(string password)
    {
        HashCalls++;
        return $"hashed:{password}";
    }

    public bool Verify(string passwordHash, string password)
    {
        VerifyCalls++;
        return passwordHash == $"hashed:{password}";
    }
}
