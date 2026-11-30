using ExpenseTracker.Api.Extensions;
using ExpenseTracker.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ExpenseTracker.Api.Controllers;

[Route("api/users")]
public sealed class UsersController(UserService users) : ApiController
{
    /// <summary>Creates an account. Public.</summary>
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingExtensions.AuthPolicy)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Register(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        var result = await users.RegisterAsync(request, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetCurrentUser), result.Value)
            : ToProblem(result.Errors);
    }

    /// <summary>Returns the authenticated user. Requires a token.</summary>
    [HttpGet("me")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
    {
        var result = await users.GetByIdAsync(User.GetUserId(), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Errors);
    }
}
