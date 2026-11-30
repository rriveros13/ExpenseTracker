using System.Globalization;
using ExpenseTracker.Domain.Common;
using ExpenseTracker.Domain.Expenses;

namespace ExpenseTracker.Domain.Tests.Expenses;

public class ExpenseTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);
    private static readonly Guid OwnerId = Guid.CreateVersion7();
    private static readonly Guid FoodCategoryId = Guid.CreateVersion7();

    private static decimal Money(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    private static Result<Expense> CreateExpense(
        Guid? categoryId = null,
        string? description = "Groceries",
        decimal? amount = 25.50m,
        DateOnly? expenseDate = null,
        bool useDefaultCategory = true,
        bool useDefaultDate = true) =>
        Expense.Create(
            OwnerId,
            useDefaultCategory ? categoryId ?? FoodCategoryId : categoryId,
            description,
            amount,
            useDefaultDate ? expenseDate ?? Today : expenseDate,
            Now);

    [Fact]
    public void Create_WithValidData_ReturnsExpense()
    {
        var result = CreateExpense(description: "  Groceries  ", amount: 25.50m, expenseDate: Today.AddDays(-3));

        Assert.True(result.IsSuccess);
        var expense = result.Value;
        Assert.Equal(7, expense.Id.Version);
        Assert.Equal(OwnerId, expense.UserId);
        Assert.Equal(FoodCategoryId, expense.CategoryId);
        Assert.Equal("Groceries", expense.Description);
        Assert.Equal(25.50m, expense.Amount);
        Assert.Equal(Today.AddDays(-3), expense.ExpenseDate);
        Assert.Equal(Now, expense.CreatedAt);
        Assert.Equal(Now, expense.UpdatedAt);
    }

    [Fact]
    public void Create_WithEmptyOwner_Throws()
    {
        // A missing owner is a programming error, not user input.
        Assert.Throws<ArgumentException>(
            () => Expense.Create(Guid.Empty, FoodCategoryId, "Groceries", 10m, Today, Now));
    }

    [Fact]
    public void Create_WithoutCategory_ReturnsCategoryRequired()
    {
        var result = CreateExpense(categoryId: null, useDefaultCategory: false);

        Assert.Equal(ExpenseErrors.CategoryRequired, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WithEmptyCategoryId_ReturnsCategoryRequired()
    {
        var result = CreateExpense(categoryId: Guid.Empty, useDefaultCategory: false);

        Assert.Equal(ExpenseErrors.CategoryRequired, Assert.Single(result.Errors));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithMissingDescription_ReturnsDescriptionRequired(string? description)
    {
        var result = CreateExpense(description: description);

        Assert.Equal(ExpenseErrors.DescriptionRequired, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WithDescriptionLongerThanMax_ReturnsDescriptionTooLong()
    {
        var result = CreateExpense(description: new string('a', Expense.DescriptionMaxLength + 1));

        Assert.Equal(ExpenseErrors.DescriptionTooLong, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WithoutAmount_ReturnsAmountRequired()
    {
        var result = CreateExpense(amount: null);

        Assert.Equal(ExpenseErrors.AmountRequired, Assert.Single(result.Errors));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.01")]
    [InlineData("-100")]
    public void Create_WithZeroOrNegativeAmount_ReturnsAmountNotPositive(string amount)
    {
        var result = CreateExpense(amount: Money(amount));

        Assert.Equal(ExpenseErrors.AmountNotPositive, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WithMoreThanTwoDecimals_ReturnsAmountTooManyDecimals()
    {
        var result = CreateExpense(amount: Money("10.123"));

        Assert.Equal(ExpenseErrors.AmountTooManyDecimals, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WithTrailingZeroDecimals_Succeeds()
    {
        // 10.500 has scale 3 but represents 10.50: it is a valid amount.
        var result = CreateExpense(amount: Money("10.500"));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_WithAmountAboveMax_ReturnsAmountTooLarge()
    {
        var result = CreateExpense(amount: Expense.MaxAmount + 0.01m);

        Assert.Equal(ExpenseErrors.AmountTooLarge, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WithAmountAtMax_Succeeds()
    {
        var result = CreateExpense(amount: Expense.MaxAmount);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_WithoutDate_ReturnsDateRequired()
    {
        var result = CreateExpense(expenseDate: null, useDefaultDate: false);

        Assert.Equal(ExpenseErrors.DateRequired, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WithDateAfterTodayEverywhereOnEarth_ReturnsDateInFuture()
    {
        // At 12:00 UTC the most advanced time zone (UTC+14) is already on the next day, but not two days ahead.
        var result = CreateExpense(expenseDate: Today.AddDays(2));

        Assert.Equal(ExpenseErrors.DateInFuture, Assert.Single(result.Errors));
    }

    [Fact]
    public void Create_WithTomorrowInUtcWhileItIsAlreadyTomorrowInUtcPlus14_Succeeds()
    {
        // A user in Kiribati (UTC+14) entering their own "today" must not be rejected.
        var result = CreateExpense(expenseDate: Today.AddDays(1));

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData("2026-11-29T09:59:00Z", false)] // 23:59 in UTC+14: the 30th has not started anywhere yet
    [InlineData("2026-11-29T10:00:00Z", true)] // 00:00 in UTC+14: the 30th has started somewhere
    public void Create_DecidesTheFutureByTheMostAdvancedTimeZone(string utcNow, bool thirtiethIsValid)
    {
        var now = DateTimeOffset.Parse(utcNow, CultureInfo.InvariantCulture);

        var result = Expense.Create(OwnerId, FoodCategoryId, "Groceries", 10m, new DateOnly(2026, 11, 30), now);

        Assert.Equal(thirtiethIsValid, result.IsSuccess);
    }

    [Fact]
    public void Create_WithTodayAsDate_Succeeds()
    {
        var result = CreateExpense(expenseDate: Today);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_WithSeveralInvalidFields_ReturnsAllErrors()
    {
        var result = CreateExpense(description: "", amount: 0m, expenseDate: Today.AddDays(2));

        Assert.Equal(3, result.Errors.Count);
        Assert.Contains(ExpenseErrors.DescriptionRequired, result.Errors);
        Assert.Contains(ExpenseErrors.AmountNotPositive, result.Errors);
        Assert.Contains(ExpenseErrors.DateInFuture, result.Errors);
    }

    [Fact]
    public void Update_WithValidData_ChangesFieldsAndUpdatedAt()
    {
        var expense = CreateExpense().Value;
        var otherCategoryId = Guid.CreateVersion7();
        var later = Now.AddHours(2);

        var result = expense.Update(otherCategoryId, " Dinner ", 40m, Today.AddDays(-1), later);

        Assert.True(result.IsSuccess);
        Assert.Equal(otherCategoryId, expense.CategoryId);
        Assert.Equal("Dinner", expense.Description);
        Assert.Equal(40m, expense.Amount);
        Assert.Equal(Today.AddDays(-1), expense.ExpenseDate);
        Assert.Equal(later, expense.UpdatedAt);
        Assert.Equal(Now, expense.CreatedAt);
        Assert.Equal(OwnerId, expense.UserId);
    }

    [Fact]
    public void Update_WithInvalidData_ReturnsErrorsAndKeepsOriginalValues()
    {
        var expense = CreateExpense(description: "Groceries", amount: 25.50m).Value;

        var result = expense.Update(FoodCategoryId, "", -5m, Today, Now.AddHours(2));

        Assert.True(result.IsFailure);
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal("Groceries", expense.Description);
        Assert.Equal(25.50m, expense.Amount);
        Assert.Equal(Now, expense.UpdatedAt);
    }

    // PostgreSQL text cannot store U+0000; a one-line description has no use for other control characters either.
    [Theory]
    [InlineData("Pay\u0000rent")]
    [InlineData("Pay\u001Brent")]
    [InlineData("Pay\nrent")]
    public void Create_WithControlCharacterInDescription_ReturnsDescriptionInvalid(string description)
    {
        var result = CreateExpense(description: description);

        Assert.Equal(ExpenseErrors.DescriptionInvalid, Assert.Single(result.Errors));
    }

    [Fact]
    public void Update_WithControlCharacterInDescription_ReturnsDescriptionInvalidAndKeepsOriginalValues()
    {
        var expense = CreateExpense(description: "Groceries").Value;

        var result = expense.Update(FoodCategoryId, "Pay\u0000rent", 30m, Today, Now.AddHours(2));

        Assert.Equal(ExpenseErrors.DescriptionInvalid, Assert.Single(result.Errors));
        Assert.Equal("Groceries", expense.Description);
    }
}
