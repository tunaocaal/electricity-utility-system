using Kcetas.Auth.Domain;
using Kcetas.Auth.Infrastructure.Persistence;
using Kcetas.Auth.Infrastructure.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Features.Login;

// POST /auth/login -> e-posta + şifre doğruysa 200 ve JWT; değilse 401.
[ApiController]
[Route("auth/login")]
public class LoginController(
    AuthDbContext db,
    IPasswordHasher<User> passwordHasher,
    TokenIssuer tokenIssuer) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest("Email and password are required.");
        }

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

        var token = tokenIssuer.Issue(user.Id, user.Email);

        return Ok(new LoginResponse(token.AccessToken, token.ExpiresAt));
    }
}
