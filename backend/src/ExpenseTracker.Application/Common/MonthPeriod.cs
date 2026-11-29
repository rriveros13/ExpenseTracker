using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Application.Common;

/// <summary>A calendar month written as "YYYY-MM", used to filter and summarize expenses.</summary>
public readonly record struct MonthPeriod(int Year, int Month)
{
    public static readonly Error InvalidFormat =
        Error.Validation("month", "expenses.month.invalid", "Month must use the format YYYY-MM.");

    // Red phase stubs: implemented in the next commit.
    public DateRange ToDateRange() => throw new NotImplementedException();

    public override string ToString() => throw new NotImplementedException();

    public static MonthPeriod FromDate(DateOnly date) => throw new NotImplementedException();

    public static bool TryParse(string? value, out MonthPeriod month) => throw new NotImplementedException();
}
