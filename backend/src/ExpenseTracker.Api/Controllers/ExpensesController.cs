using ExpenseTracker.Api.Extensions;
using ExpenseTracker.Application.Common;
using ExpenseTracker.Application.Expenses;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Controllers;

/// <summary>CRUD for the authenticated user's expenses. Requires a token (fallback policy).</summary>
[Route("api/expenses")]
public sealed class ExpensesController(ExpenseService expenses) : ApiController
{
    /// <summary>Lists the user's expenses, newest first, optionally only those of one month ("YYYY-MM").</summary>
    [HttpGet]
    [ProducesResponseType<PagedList<ExpenseResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> List(
        [FromQuery] string? month = null,
        [FromQuery] int page = Paging.DefaultPage,
        [FromQuery] int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await expenses.ListAsync(
            User.GetUserId(), new ExpenseListQuery(month, page, pageSize), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Errors);
    }

    /// <summary>Totals for one month ("YYYY-MM", current UTC month by default), overall and per category.</summary>
    [HttpGet("summary")]
    [ProducesResponseType<ExpenseSummaryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> Summary([FromQuery] string? month, CancellationToken cancellationToken)
    {
        var result = await expenses.GetSummaryAsync(User.GetUserId(), month, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Errors);
    }

    /// <summary>Returns one expense. Another user's expense is reported as not found.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ExpenseResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await expenses.GetAsync(User.GetUserId(), id, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Errors);
    }

    [HttpPost]
    [ProducesResponseType<ExpenseResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> Create(ExpenseRequest request, CancellationToken cancellationToken)
    {
        var result = await expenses.CreateAsync(User.GetUserId(), request, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : ToProblem(result.Errors);
    }

    /// <summary>Replaces the editable fields of an expense.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<ExpenseResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Update(Guid id, ExpenseRequest request, CancellationToken cancellationToken)
    {
        var result = await expenses.UpdateAsync(User.GetUserId(), id, request, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Errors);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await expenses.DeleteAsync(User.GetUserId(), id, cancellationToken);

        return result.IsSuccess ? NoContent() : ToProblem(result.Errors);
    }
}
