using Kcetas.Auth.Domain;
using Kcetas.Auth.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Features.Login;

// POST /auth/login -> e-posta + şifre doğruysa 200 ve token çifti (access + refresh); değilse 401.
// Art arda 5 yanlış şifrede hesap 15 dk kilitlenir: o sürede 429.
[ApiController]
[Route("auth/login")]
public class LoginController(
    AuthDbContext db,
    IPasswordHasher<User> passwordHasher,
    Sessions sessions,
    TimeProvider clock) : ControllerBase
{
    // Kullanıcı yokken de bir hash doğrulaması yapmak için. Yoksa "yok" cevabı (hash'siz) çok hızlı,
    // "şifre yanlış" cevabı (hash'li) yavaş döner; saldırgan süreyi ölçüp hangi e-postaların
    // kayıtlı olduğunu anlayabilirdi.
    private static readonly string DummyHash =
        new PasswordHasher<User>().HashPassword(null!, Guid.NewGuid().ToString());

    [HttpPost]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        // Boş/hatalı alanları buraya gelmeden [ApiController] reddetti (bkz. Request attribute'ları).
        var now = clock.GetUtcNow();
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await db.Users.FirstOrDefaultAsync(x => x.Email == email, ct);

        // Kullanıcı yoksa da şifre yanlışsa da AYNI cevap: dışarıdan biri
        // "bu e-posta kayıtlı mı?" sorusunu login ekranıyla öğrenemesin.
        if (user is null)
        {
            passwordHasher.VerifyHashedPassword(null!, DummyHash, request.Password);
            return Unauthorized("Invalid email or password.");
        }

        // Kilitliyse şifreye hiç bakma: doğru şifre de kilidi açmaz, yoksa kilidin anlamı kalmaz.
        if (user.IsLockedOut(now))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, "Too many failed attempts. Try again later.");
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (result == PasswordVerificationResult.Failed)
        {
            user.RecordFailedLogin(now);
            await db.SaveChangesAsync(ct);

            return Unauthorized("Invalid email or password.");
        }

        user.RecordSuccessfulLogin();
        var response = sessions.Start(user);
        await db.SaveChangesAsync(ct);

        return Ok(response);
    }
}
