using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Infrastructure.Persistence;
using Kcetas.Auth.Infrastructure.Tokens;
using Kcetas.Auth.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Features.Refresh;

public sealed record RefreshRequest([Required] string RefreshToken);

// POST /auth/refresh -> geçerli refresh token karşılığında yeni çift. Eski token iptal edilir (rotation).
// [Authorize] YOK: access token'ın süresi zaten dolmuş olabilir; kimlik kanıtı refresh token'ın kendisi.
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

        // İptal edilmiş bir token tekrar geldi: ya istemci hata yaptı ya da token çalındı ve
        // biri (saldırgan ya da asıl kullanıcı) onu zaten kullandı. Hangisi olduğunu bilemeyiz;
        // güvenli taraf: kullanıcının bütün oturumlarını kapat, herkes yeniden giriş yapsın.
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

        // İptal + yeni token tek kayıtta (tek transaction).
        await db.SaveChangesAsync(ct);

        return Ok(response);
    }
}
