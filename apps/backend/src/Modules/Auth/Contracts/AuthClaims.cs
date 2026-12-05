using System.Security.Claims;

namespace Kcetas.Auth.Contracts;

// The only thing the Auth module exposes: how to read the information in the token. Other
// modules (Meters, ...) do not have to know the name or format of the "sub" claim; if Auth
// changes it, only this file changes.
public static class AuthClaims
{
    // The claim holding the user's Id in the token (JWT standard: "subject").
    public const string UserId = "sub";

    // The signed-in user's Id; null when there is no token or it is malformed.
    public static Guid? GetUserId(this ClaimsPrincipal user)
    {
        return Guid.TryParse(user.FindFirst(UserId)?.Value, out var id) ? id : null;
    }
}
