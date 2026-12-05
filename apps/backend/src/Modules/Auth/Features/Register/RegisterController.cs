using Kcetas.Auth.Domain;
using Kcetas.Auth.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Features.Register;

// POST /auth/register -> yeni kullanıcı. 201 Created; e-posta kullanılıyorsa 409.
[ApiController]
[Route("auth/register")]
public class RegisterController(
    AuthDbContext db,
    IPasswordHasher<User> passwordHasher,
    TimeProvider clock) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        // Şimdilik en temel kontrol; ayrıntılı doğrulama (format, uzunluk...) sonraki adımlarda.
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest("Email and password are required.");
        }

        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(x => x.Email == email, ct))
        {
            return Conflict("This email is already registered.");
        }

        // Şifre -> tek yönlü hash (PBKDF2 + rastgele salt). Şifrenin kendisi hiçbir yere yazılmaz.
        var passwordHash = passwordHasher.HashPassword(null!, request.Password);

        // "User" tek başına ControllerBase.User (giriş yapan kişi) demek; bizimkini Domain. ile belirtiyoruz.
        var user = Domain.User.Create(email, passwordHash, clock.GetUtcNow());

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return Created($"/users/{user.Id}", new UserResponse(user.Id, user.Email, user.CreatedAt));
    }
}
