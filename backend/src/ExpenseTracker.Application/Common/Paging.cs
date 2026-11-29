using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Application.Common;

/// <summary>Pagination limits. A maximum page size keeps a single request from loading everything.</summary>
public static class Paging
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 50;

    public static readonly Error PageInvalid =
        Error.Validation("page", "paging.page.invalid", "Page must be 1 or greater.");

    public static readonly Error PageSizeInvalid =
        Error.Validation("pageSize", "paging.page_size.invalid", $"Page size must be between 1 and {MaxPageSize}.");

    public static Error[] Validate(int page, int pageSize) =>
        new[]
            {
                page < 1 ? PageInvalid : null,
                pageSize is < 1 or > MaxPageSize ? PageSizeInvalid : null,
            }
            .OfType<Error>()
            .ToArray();
}
