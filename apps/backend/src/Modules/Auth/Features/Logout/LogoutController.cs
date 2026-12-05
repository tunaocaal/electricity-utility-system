using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Infrastructure.Persistence;
using Kcetas.Auth.Infrastructure.Tokens;
using Kcetas.Auth.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Features.Logout;

public sealed record LogoutRequest([Required] string RefreshToken);

// POST /auth/logout -> revoke the refresh token. Always 204: the result is the same (signed out) even if the token
// was already invalid. Note: the access token in hand keeps working until it expires (at most 15 min); that is how
// JWT works.
[ApiController]
[Route("auth/logout")]
[EnableRateLimiting(AuthRateLimits.Policy)]
public class LogoutController(AuthDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Logout(LogoutRequest request, CancellationToken ct)
    {
        var hash = RefreshTokenValues.Hash(request.RefreshToken);

        var token = await db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);

        if (token is not null)
        {
            token.Revoke(clock.GetUtcNow());
            await db.SaveChangesAsync(ct);
        }

        return NoContent();
    }
}
