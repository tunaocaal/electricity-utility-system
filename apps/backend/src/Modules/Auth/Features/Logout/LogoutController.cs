using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Infrastructure.Persistence;
using Kcetas.Auth.Infrastructure.Tokens;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Features.Logout;

public sealed record LogoutRequest([Required] string RefreshToken);

// POST /auth/logout -> refresh token'ı iptal et. Hep 204: token zaten geçersiz olsa da sonuç aynı (çıkış yapılmış).
// Not: elindeki access token süresi (en fazla 15 dk) dolana kadar çalışmaya devam eder; JWT'nin doğası bu.
[ApiController]
[Route("auth/logout")]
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
