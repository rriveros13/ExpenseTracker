using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Domain.Common;
using ExpenseTracker.Domain.Expenses;
using ExpenseTracker.Domain.Users;
using Microsoft.Extensions.Options;

namespace ExpenseTracker.Infrastructure.DemoData;

/// <summary>
/// Creates the demo accounts and their expenses through the Domain factories, so seed data obeys the same rules
/// as user input. Idempotent: an account that already exists is left untouched.
/// </summary>
public sealed class DemoDataSeeder(
    IUserRepository users,
    IExpenseRepository expenses,
    ICategoryRepository categories,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider,
    IOptions<DemoDataOptions> options)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var categoryIds = (await categories.ListAsync(cancellationToken))
            .ToDictionary(category => category.Name, category => category.Id, StringComparer.OrdinalIgnoreCase);

        foreach (var account in DemoAccounts.All)
        {
            // Checked first so a restart does not pay for hashing a password that will not be used.
            if (await users.GetByEmailAsync(account.Email, cancellationToken) is not null)
            {
                continue;
            }

            var user = EnsureValid(
                User.Create(account.Email, account.DisplayName, settings.Password, passwordHasher.Hash, now),
                account.Email);

            // Known limitation: accounts and expenses are not written in one transaction. If seeding stopped
            // halfway, that account keeps partial demo data. Acceptable for demo data; not for real imports.
            if (!await users.TryAddAsync(user, cancellationToken))
            {
                continue;
            }

            foreach (var item in account.Expenses)
            {
                if (!categoryIds.TryGetValue(item.Category, out var categoryId))
                {
                    throw new InvalidOperationException($"Demo category '{item.Category}' is not in the catalog.");
                }

                var expense = EnsureValid(
                    Expense.Create(user.Id, categoryId, item.Description, item.Amount, today.AddDays(-item.DaysAgo), now),
                    $"{account.Email}: {item.Description}");

                await expenses.AddAsync(expense, cancellationToken);
            }
        }
    }

    // Invalid demo data (e.g. a too-short configured password) is a configuration bug: fail loudly at startup.
    private static T EnsureValid<T>(Result<T> result, string what) =>
        result.IsSuccess
            ? result.Value
            : throw new InvalidOperationException(
                $"Invalid demo data for '{what}': {string.Join(" ", result.Errors.Select(error => error.Message))}");
}
