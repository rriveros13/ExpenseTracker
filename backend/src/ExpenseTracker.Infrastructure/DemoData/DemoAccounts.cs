namespace ExpenseTracker.Infrastructure.DemoData;

public sealed record DemoExpense(string Category, string Description, decimal Amount, int DaysAgo);

public sealed record DemoAccount(string Email, string DisplayName, IReadOnlyList<DemoExpense> Expenses);

/// <summary>
/// The demo data set. Dates are relative to "today" so the current and previous month always have data.
/// Two accounts make it easy to show that one user never sees the other's expenses.
/// </summary>
public static class DemoAccounts
{
    public static readonly IReadOnlyList<DemoAccount> All =
    [
        new("ana.demo@example.com", "Ana Demo",
        [
            new("Food", "Supermarket", 82.40m, 2),
            new("Transport", "Bus card top-up", 20.00m, 3),
            new("Food", "Lunch with coworkers", 18.90m, 5),
            new("Health", "Pharmacy", 23.80m, 7),
            new("Food", "Bakery", 6.50m, 9),
            new("Entertainment", "Cinema", 24.00m, 10),
            new("Transport", "Taxi", 14.70m, 12),
            new("Food", "Supermarket", 95.10m, 16),
            new("Utilities", "Electricity bill", 64.30m, 21),
            new("Education", "Online course", 49.00m, 25),
            new("Housing", "Rent", 850.00m, 27),
            new("Food", "Dinner out", 42.00m, 33),
            new("Transport", "Fuel", 55.00m, 38),
            new("Entertainment", "Streaming subscription", 12.99m, 40),
            new("Utilities", "Internet", 39.99m, 44),
            new("Housing", "Rent", 850.00m, 57),
        ]),
        new("beto.demo@example.com", "Beto Demo",
        [
            new("Food", "Groceries", 60.20m, 1),
            new("Transport", "Train ticket", 8.40m, 4),
            new("Entertainment", "Concert", 75.00m, 15),
            new("Utilities", "Phone bill", 29.90m, 20),
            new("Other", "Gift", 35.00m, 35),
        ]),
    ];
}
