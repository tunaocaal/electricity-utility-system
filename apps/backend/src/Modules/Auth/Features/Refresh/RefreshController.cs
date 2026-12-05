using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Infrastructure.Persistence;
using Kcetas.Auth.Infrastructure.Tokens;
using Kcetas.Auth.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Features.Refresh;

public sealed record RefreshRequest([Required] string RefreshToken);

// POST /auth/refresh -> a new pair for a valid refresh token. The old token is revoked (rotation). NO
// [Authorize]: the access token may already have expired; the proof of identity is the refresh token
// itself.
[ApiController]
[Route("auth/refresh")]
[EnableRateLimiting(AuthRateLimits.Policy)]
public class RefreshController(AuthDbContext db, Sessions sessions, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Refresh(RefreshRequest request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var hash = RefreshTokenValues.Hash(request.RefreshToken);

        var token = await db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);

        if (token is null)
        {
            return Unauthorized("Invalid refresh token.");
        }

        // A revoked token came back: either the client made a mistake or the token was stolen
        // and someone (the attacker or the real user) already used it. We cannot tell which;
        // the safe choice: end all of the user's sessions so everyone signs in again.
        if (token.IsRevoked)
        {
            await db.RefreshTokens
                .Where(x => x.UserId == token.UserId && x.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, now), ct);

            return Unauthorized("Invalid refresh token.");
        }

        if (token.IsExpired(now))
        {
            return Unauthorized("Refresh token expired.");
        }

        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == token.UserId, ct);

        if (user is null)
        {
            return Unauthorized("Invalid refresh token.");
        }

        token.Revoke(now);
        var response = sessions.Start(user);

        // Revoke + new token in one save (one transaction).
        await db.SaveChangesAsync(ct);

        return Ok(response);
    }
}
