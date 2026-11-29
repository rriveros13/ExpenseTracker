using ExpenseTracker.Application.Common;

namespace ExpenseTracker.Application.Tests.Common;

public class MonthPeriodTests
{
    [Fact]
    public void TryParse_WithValidMonth_ReturnsYearAndMonth()
    {
        var parsed = MonthPeriod.TryParse("2026-11", out var month);

        Assert.True(parsed);
        Assert.Equal(new MonthPeriod(2026, 11), month);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2026-13")]
    [InlineData("2026-00")]
    [InlineData("2026-1")]
    [InlineData("2026/11")]
    [InlineData("26-11")]
    [InlineData("2026-11-01")]
    [InlineData("nov-2026")]
    public void TryParse_WithInvalidValue_ReturnsFalse(string? value)
    {
        Assert.False(MonthPeriod.TryParse(value, out _));
    }

    [Fact]
    public void ToDateRange_GoesFromFirstDayToFirstDayOfNextMonth()
    {
        var range = new MonthPeriod(2026, 11).ToDateRange();

        Assert.Equal(new DateOnly(2026, 11, 1), range.From);
        Assert.Equal(new DateOnly(2026, 12, 1), range.ToExclusive);
    }

    [Fact]
    public void ToDateRange_ForDecember_EndsOnJanuaryFirstOfNextYear()
    {
        var range = new MonthPeriod(2026, 12).ToDateRange();

        Assert.Equal(new DateOnly(2027, 1, 1), range.ToExclusive);
    }

    [Fact]
    public void ToString_UsesYearDashMonthWithLeadingZero()
    {
        Assert.Equal("2026-03", new MonthPeriod(2026, 3).ToString());
    }

    [Fact]
    public void FromDate_ReturnsTheMonthContainingTheDate()
    {
        Assert.Equal(new MonthPeriod(2026, 11), MonthPeriod.FromDate(new DateOnly(2026, 11, 29)));
    }
}
