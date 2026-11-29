using ExpenseTracker.Application.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Controllers;

[Route("api/categories")]
public sealed class CategoriesController(CategoryService categories) : ApiController
{
    /// <summary>The category catalog. Public: it contains no personal data.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<CategoryResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await categories.ListAsync(cancellationToken));
}
