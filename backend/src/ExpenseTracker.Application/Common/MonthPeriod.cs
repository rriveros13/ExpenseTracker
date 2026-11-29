using System.Globalization;
using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Application.Common;

/// <summary>A calendar month written as "YYYY-MM", used to filter and summarize expenses.</summary>
public readonly record struct MonthPeriod(int Year, int Month)
{
    public static readonly Error InvalidFormat =
        Error.Validation("month", "expenses.month.invalid", "Month must use the format YYYY-MM.");

    /// <summary>From the 1st of the month (included) to the 1st of the next month (excluded).</summary>
    public DateRange ToDateRange()
    {
        var firstDay = new DateOnly(Year, Month, 1);
        return new DateRange(firstDay, firstDay.AddMonths(1));
    }

    public override string ToString() => $"{Year:D4}-{Month:D2}";

    public static MonthPeriod FromDate(DateOnly date) => new(date.Year, date.Month);

    /// <summary>Accepts exactly "YYYY-MM" with a month between 01 and 12.</summary>
    public static bool TryParse(string? value, out MonthPeriod month)
    {
        month = default;

        if (value is null
            || !DateOnly.TryParseExact(value, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var firstDay))
        {
            return false;
        }

        month = FromDate(firstDay);
        return true;
    }
}
