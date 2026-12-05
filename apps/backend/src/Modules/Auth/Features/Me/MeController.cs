using Kcetas.Auth.Contracts;
using Kcetas.Auth.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Features.Me;

// GET /auth/me -> token'ın sahibi olan kullanıcı. Token yoksa / geçersizse 401.
[ApiController]
[Route("auth/me")]
[Authorize]
public class MeController(AuthDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<UserResponse>(200)]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        // Buraya gelindiyse token geçerli: imzası doğru, süresi dolmamış.
        // User = token'dan okunan kişi; GetUserId "sub" claim'ini okur (bkz. Contracts/AuthClaims).
        if (User.GetUserId() is not { } userId)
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
