using System.Security.Claims;
using Kcetas.Auth.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Kcetas.Auth.Features.Me;

// GET /auth/me -> token'ın sahibi olan kullanıcı. Token yoksa / geçersizse 401.
[ApiController]
[Route("auth/me")]
[Authorize]
public class MeController(AuthDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        // Buraya gelindiyse token geçerli: imzası doğru, süresi dolmamış.
        // User = token'dan okunan kişi; "sub" claim'i TokenIssuer'ın yazdığı kullanıcı Id'si.
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
        {
            return Unauthorized();
        }

        var user = await db.Users
            .Where(x => x.Id == userId)
            .Select(x => new UserResponse(x.Id, x.Email, x.Role, x.CreatedAt))
            .FirstOrDefaultAsync(ct);

        // Token geçerli ama kullanıcı bu arada silinmiş olabilir.
        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(user);
    }
}
