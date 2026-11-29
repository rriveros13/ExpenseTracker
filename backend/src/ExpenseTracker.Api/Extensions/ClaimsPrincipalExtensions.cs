using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ExpenseTracker.Api.Extensions;

internal static class ClaimsPrincipalExtensions
{
    /// <summary>Id of the authenticated user, taken from the token's "sub" claim.</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var subject = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(subject, out var userId)
            ? userId
            : throw new InvalidOperationException("The authenticated user has no valid 'sub' claim.");
    }
}
