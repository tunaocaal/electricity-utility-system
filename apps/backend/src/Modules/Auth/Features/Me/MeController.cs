using Kcetas.Auth.Contracts;
using Kcetas.Auth.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Features.Me;

// GET /auth/me -> the user who owns the token. 401 without a token / with an invalid one.
[ApiController]
[Route("auth/me")]
[Authorize]
public class MeController(AuthDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<UserResponse>(200)]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        // Reaching here means the token is valid: signature correct, not expired. User = the person
        // read from the token; GetUserId reads the "sub" claim (see Contracts/AuthClaims).
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var user = await db.Users
            .Where(x => x.Id == userId)
            .Select(x => new UserResponse(x.Id, x.Email, x.Role, x.CreatedAt))
            .FirstOrDefaultAsync(ct);

        // The token is valid but the user may have been deleted in the meantime.
        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(user);
    }
}
