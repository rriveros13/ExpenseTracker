namespace ExpenseTracker.Application.Common;

/// <summary>
/// Half-open date range: <see cref="From"/> is included, <see cref="ToExclusive"/> is not.
/// "date &gt;= From AND date &lt; ToExclusive" never misses the last day of a month and lets the index be used.
/// </summary>
public readonly record struct DateRange(DateOnly From, DateOnly ToExclusive)
{
    /// <summary>No date filter.</summary>
    public static readonly DateRange All = new(DateOnly.MinValue, DateOnly.MaxValue);
}
