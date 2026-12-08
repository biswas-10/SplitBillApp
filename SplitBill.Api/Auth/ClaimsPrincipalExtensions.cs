using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace SplitBill.Api.Auth;

internal static class ClaimsPrincipalExtensions
{
    public static Guid GetRequiredUserId(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(raw, out var userId) || userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("Authenticated user claim is missing.");
        }

        return userId;
    }

    public static string GetRequiredUsername(this ClaimsPrincipal principal)
    {
        var username = principal.FindFirstValue(JwtRegisteredClaimNames.UniqueName)
            ?? principal.FindFirstValue(ClaimTypes.Name);

        if (string.IsNullOrWhiteSpace(username))
        {
            throw new UnauthorizedAccessException("Authenticated username claim is missing.");
        }

        return username;
    }
}
