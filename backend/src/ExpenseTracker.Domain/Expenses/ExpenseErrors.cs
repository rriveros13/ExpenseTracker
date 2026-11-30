using System.Globalization;
using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Domain.Expenses;

/// <summary>Errors related to expenses. Validation field names match the API request body.</summary>
public static class ExpenseErrors
{
    public static readonly Error NotFound =
        Error.NotFound("expenses.not_found", "Expense was not found.");

    public static readonly Error CategoryRequired =
        Error.Validation("categoryId", "expenses.category.required", "Category is required.");

    public static readonly Error CategoryNotFound =
        Error.Validation("categoryId", "expenses.category.not_found", "Category does not exist.");

    public static readonly Error DescriptionRequired =
        Error.Validation("description", "expenses.description.required", "Description is required.");

    public static readonly Error DescriptionTooLong =
        Error.Validation("description", "expenses.description.too_long", $"Description must be at most {Expense.DescriptionMaxLength} characters.");

    public static readonly Error DescriptionInvalid =
        Error.Validation("description", "expenses.description.invalid", "Description cannot contain control characters.");

    public static readonly Error AmountRequired =
        Error.Validation("amount", "expenses.amount.required", "Amount is required.");

    public static readonly Error AmountNotPositive =
        Error.Validation("amount", "expenses.amount.not_positive", "Amount must be greater than zero.");

    public static readonly Error AmountTooManyDecimals =
        Error.Validation("amount", "expenses.amount.too_many_decimals", "Amount can have at most 2 decimal places.");

    public static readonly Error AmountTooLarge =
        Error.Validation(
            "amount",
            "expenses.amount.too_large",
            $"Amount must be at most {Expense.MaxAmount.ToString("N2", CultureInfo.InvariantCulture)}.");

    public static readonly Error DateRequired =
        Error.Validation("expenseDate", "expenses.date.required", "Expense date is required.");

    public static readonly Error DateInFuture =
        Error.Validation("expenseDate", "expenses.date.in_future", "Expense date cannot be in the future.");
}
