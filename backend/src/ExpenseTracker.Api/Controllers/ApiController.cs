using ExpenseTracker.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Controllers;

/// <summary>Base for API controllers. Translates expected business errors into problem details (RFC 9457).</summary>
[ApiController]
public abstract class ApiController : ControllerBase
{
    protected IActionResult ToProblem(IReadOnlyList<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (errors.Count == 0)
        {
            throw new ArgumentException("At least one error is required.", nameof(errors));
        }

        // Validation errors are returned together, keyed by request field, so a form can show each one in place.
        if (errors.All(error => error.Type == ErrorType.Validation))
        {
            foreach (var error in errors)
            {
                ModelState.AddModelError(error.Field ?? string.Empty, error.Message);
            }

            return ValidationProblem(ModelState);
        }

        var first = errors.First(error => error.Type != ErrorType.Validation);
        var statusCode = first.Type switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status400BadRequest,
        };

        var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, statusCode, detail: first.Message);

        // Stable machine-readable code for clients, e.g. "users.email.already_in_use".
        problem.Extensions["code"] = first.Code;

        return new ObjectResult(problem) { StatusCode = statusCode };
    }
}
