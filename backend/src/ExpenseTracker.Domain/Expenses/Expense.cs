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

    // Red phase stub: implemented in the next commit.
    public static Result<Expense> Create(
        Guid userId,
        Guid? categoryId,
        string? description,
        decimal? amount,
        DateOnly? expenseDate,
        DateTimeOffset now) => throw new NotImplementedException();

    // Red phase stub: implemented in the next commit.
    public Result Update(
        Guid? categoryId,
        string? description,
        decimal? amount,
        DateOnly? expenseDate,
        DateTimeOffset now) => throw new NotImplementedException();
}
