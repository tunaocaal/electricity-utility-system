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

// POST /auth/register -> yeni kullanıcı. Sadece Admin çağırabilir (diğerlerine 403, token yoksa 401).
// 201 Created; e-posta kullanılıyorsa 409.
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
        // Boş/hatalı alanları buraya gelmeden [ApiController] reddetti (bkz. Request attribute'ları).
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(x => x.Email == email, ct))
        {
            return Conflict("This email is already registered.");
        }

        // Şifre -> tek yönlü hash (PBKDF2 + rastgele salt). Şifrenin kendisi hiçbir yere yazılmaz.
        var passwordHash = passwordHasher.HashPassword(null!, request.Password);

        // "User" tek başına ControllerBase.User (giriş yapan kişi) demek; bizimkini Domain. ile belirtiyoruz.
        var user = Domain.User.Create(email, passwordHash, request.Role, clock.GetUtcNow());

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return Created($"/users/{user.Id}", new UserResponse(user.Id, user.Email, user.Role, user.CreatedAt));
    }
}
