using Kcetas.Auth.Domain;
using Kcetas.Auth.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Features.Login;

// POST /auth/login -> e-posta + şifre doğruysa 200 ve token çifti (access + refresh); değilse 401.
[ApiController]
[Route("auth/login")]
public class LoginController(
    AuthDbContext db,
    IPasswordHasher<User> passwordHasher,
    Sessions sessions) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        // Boş/hatalı alanları buraya gelmeden [ApiController] reddetti (bkz. Request attribute'ları).
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await db.Users.FirstOrDefaultAsync(x => x.Email == email, ct);

        // Kullanıcı yoksa da şifre yanlışsa da AYNI cevap: dışarıdan biri
        // "bu e-posta kayıtlı mı?" sorusunu login ekranıyla öğrenemesin.
        if (user is null)
        {
            return Unauthorized("Invalid email or password.");
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (result == PasswordVerificationResult.Failed)
        {
            return Unauthorized("Invalid email or password.");
        }

        var response = sessions.Start(user);
        await db.SaveChangesAsync(ct);

        return Ok(response);
    }
}
