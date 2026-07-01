using System.Security.Claims;

namespace TaskFlow.Api.Auth;

/// <summary>Convenience accessors for the authenticated principal's claims.</summary>
public static class CurrentUser
{
    /// <summary>The authenticated user's id, or null if unauthenticated.</summary>
    public static Guid? GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
