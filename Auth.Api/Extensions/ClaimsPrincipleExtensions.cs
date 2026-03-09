using System.Security.Claims;

namespace Auth.Api.Extensions;

public static class ClaimsPrincipleExtensions
{
    public static string? GetIdentityId(this ClaimsPrincipal? principal)
    {
        var identityId = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        return identityId;
    }
}