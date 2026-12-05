using Kcetas.Auth.Contracts;
using Kcetas.Auth.Domain;
using Kcetas.Auth.Infrastructure.Persistence;
using Kcetas.Auth.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Features.Register;

// POST /auth/register -> new user. Admin only (403 for others, 401 without a token). 201 Created; 409
// if the email is taken.
[ApiController]
[Route("auth/register")]
[EnableRateLimiting(AuthRateLimits.Policy)]
[Authorize(Policy = AuthPolicies.ManageUsers)]
public class RegisterController(
    AuthDbContext db,
    IPasswordHasher<User> passwordHasher,
    TimeProvider clock) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<UserResponse>(201)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        // [ApiController] already rejected empty/invalid fields before this point (see the request attributes).
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(x => x.Email == email, ct))
        {
            return Conflict("This email is already registered.");
        }

        // Password -> one-way hash (PBKDF2 + random salt). The password itself is never written anywhere.
        var passwordHash = passwordHasher.HashPassword(null!, request.Password);

        // "User" alone means ControllerBase.User (the signed-in person); ours is qualified with Domain.
        var user = Domain.User.Create(email, passwordHash, request.Role, clock.GetUtcNow());

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return Created($"/users/{user.Id}", new UserResponse(user.Id, user.Email, user.Role, user.CreatedAt));
    }
}
