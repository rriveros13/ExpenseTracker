using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Domain.Expenses;

public sealed class Expense
{
    public const int DescriptionMaxLength = 200;

    /// <summary>Largest value that fits the numeric(12,2) column.</summary>
    public const decimal MaxAmount = 9_999_999_999.99m;

    private Expense(
        Guid id,
        Guid userId,
        Guid categoryId,
        string description,
        decimal amount,
        DateOnly expenseDate,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        Id = id;
        UserId = userId;
        CategoryId = categoryId;
        Description = description;
        Amount = amount;
        ExpenseDate = expenseDate;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public Guid Id { get; }

    /// <summary>Owner. Only this user can read, change or delete the expense.</summary>
    public Guid UserId { get; }

    public Guid CategoryId { get; private set; }

    public string Description { get; private set; }

    public decimal Amount { get; private set; }

    public DateOnly ExpenseDate { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Validates the input and creates an expense owned by <paramref name="userId"/>.</summary>
    public static Result<Expense> Create(
        Guid userId,
        Guid? categoryId,
        string? description,
        decimal? amount,
        DateOnly? expenseDate,
        DateTimeOffset now)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("An expense must have an owner.", nameof(userId));
        }

        var trimmedDescription = description?.Trim() ?? string.Empty;
        var errors = Validate(categoryId, trimmedDescription, amount, expenseDate, now);

        if (errors.Length > 0)
        {
            return Result<Expense>.Failure(errors);
        }

        return new Expense(
            Guid.CreateVersion7(now),
            userId,
            categoryId!.Value,
            trimmedDescription,
            amount!.Value,
            expenseDate!.Value,
            createdAt: now,
            updatedAt: now);
    }

    /// <summary>Replaces the editable fields. Nothing changes unless every rule passes.</summary>
    public Result Update(
        Guid? categoryId,
        string? description,
        decimal? amount,
        DateOnly? expenseDate,
        DateTimeOffset now)
    {
        var trimmedDescription = description?.Trim() ?? string.Empty;
        var errors = Validate(categoryId, trimmedDescription, amount, expenseDate, now);

        if (errors.Length > 0)
        {
            return Result.Failure(errors);
        }

        CategoryId = categoryId!.Value;
        Description = trimmedDescription;
        Amount = amount!.Value;
        ExpenseDate = expenseDate!.Value;
        UpdatedAt = now;

        return Result.Success();
    }

    /// <summary>Rebuilds an expense that was already validated and stored. Used by persistence only.</summary>
    public static Expense Restore(
        Guid id,
        Guid userId,
        Guid categoryId,
        string description,
        decimal amount,
        DateOnly expenseDate,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt) =>
        new(id, userId, categoryId, description, amount, expenseDate, createdAt, updatedAt);

    private static Error[] Validate(
        Guid? categoryId,
        string description,
        decimal? amount,
        DateOnly? expenseDate,
        DateTimeOffset now) =>
        new[]
            {
                ValidateCategory(categoryId),
                ValidateDescription(description),
                ValidateAmount(amount),
                ValidateDate(expenseDate, now),
            }
            .OfType<Error>()
            .ToArray();

    private static Error? ValidateCategory(Guid? categoryId) =>
        categoryId is null || categoryId == Guid.Empty ? ExpenseErrors.CategoryRequired : null;

    // A description is one line of text: control characters are rejected, including U+0000, which PostgreSQL
    // text cannot store (it used to end the request in a 500).
    private static Error? ValidateDescription(string description) => description switch
    {
        { Length: 0 } => ExpenseErrors.DescriptionRequired,
        { Length: > DescriptionMaxLength } => ExpenseErrors.DescriptionTooLong,
        _ when description.Any(char.IsControl) => ExpenseErrors.DescriptionInvalid,
        _ => null,
    };

    private static Error? ValidateAmount(decimal? amount) => amount switch
    {
        null => ExpenseErrors.AmountRequired,
        <= 0m => ExpenseErrors.AmountNotPositive,
        > MaxAmount => ExpenseErrors.AmountTooLarge,

        // Compare values, not scale: 10.500 equals 10.50 and is valid; 10.123 is not.
        { } value when decimal.Round(value, 2) != value => ExpenseErrors.AmountTooManyDecimals,
        _ => null,
    };

    // An expense date is "in the future" only when that day has not started anywhere on Earth yet.
    // UTC+14 (Line Islands, Kiribati) is the most advanced time zone, so its current date is the latest valid one:
    // every user's local "today" is accepted, whatever their time zone, and no truly future date is.
    private static readonly TimeSpan MostAdvancedUtcOffset = TimeSpan.FromHours(14);

    private static Error? ValidateDate(DateOnly? expenseDate, DateTimeOffset now) => expenseDate switch
    {
        null => ExpenseErrors.DateRequired,
        { } date when date > LatestCurrentDate(now) => ExpenseErrors.DateInFuture,
        _ => null,
    };

    private static DateOnly LatestCurrentDate(DateTimeOffset now) =>
        DateOnly.FromDateTime(now.ToOffset(MostAdvancedUtcOffset).DateTime);
}
