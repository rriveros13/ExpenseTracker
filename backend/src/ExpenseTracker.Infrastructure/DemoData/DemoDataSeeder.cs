using ExpenseTracker.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace ExpenseTracker.Infrastructure.DemoData;

/// <summary>
/// Creates the demo accounts and their expenses through the Domain factories, so seed data obeys the same rules
/// as user input. Idempotent: an account that already exists is left untouched.
/// </summary>
// Red phase stub: implemented in the next commit.
#pragma warning disable CS9113
public sealed class DemoDataSeeder(
    IUserRepository users,
    IExpenseRepository expenses,
    ICategoryRepository categories,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider,
    IOptions<DemoDataOptions> options)
#pragma warning restore CS9113
{
    public Task SeedAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
}
