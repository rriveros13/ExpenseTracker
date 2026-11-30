using System.Globalization;
using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Application.Common;

/// <summary>A calendar month written as "YYYY-MM", used to filter and summarize expenses.</summary>
public readonly record struct MonthPeriod(int Year, int Month)
{
    // Supported range, shared with the frontend. It keeps "first day of the next month" inside DateOnly
    // (9999-12 would overflow) and avoids JavaScript's two-digit-year quirk on the client.
    public const int EarliestYear = 1900;
    public const int LatestYear = 2999;

    public static readonly Error InvalidFormat =
        Error.Validation(
            "month",
            "expenses.month.invalid",
            $"Month must use the format YYYY-MM, between {EarliestYear}-01 and {LatestYear}-12.");

    /// <summary>From the 1st of the month (included) to the 1st of the next month (excluded).</summary>
    public DateRange ToDateRange()
    {
        var firstDay = new DateOnly(Year, Month, 1);
        return new DateRange(firstDay, firstDay.AddMonths(1));
    }

    public override string ToString() => $"{Year:D4}-{Month:D2}";

    public static MonthPeriod FromDate(DateOnly date) => new(date.Year, date.Month);

    /// <summary>Accepts exactly "YYYY-MM" with a month between 01 and 12 and a year in the supported range.</summary>
    public static bool TryParse(string? value, out MonthPeriod month)
    {
        month = default;

        if (value is null
            || !DateOnly.TryParseExact(value, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var firstDay)
            || firstDay.Year is < EarliestYear or > LatestYear)
        {
            return false;
        }

        month = FromDate(firstDay);
        return true;
    }
}
