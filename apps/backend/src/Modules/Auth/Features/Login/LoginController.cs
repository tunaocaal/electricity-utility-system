using Kcetas.Auth.Domain;
using Kcetas.Auth.Infrastructure.Persistence;
using Kcetas.Auth.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Features.Login;

// POST /auth/login -> e-posta + şifre doğruysa 200 ve token çifti (access + refresh); değilse 401.
// Art arda 5 yanlış şifrede hesap 15 dk kilitlenir: o sürede doğru şifre de 401 alır.
[ApiController]
[Route("auth/login")]
[EnableRateLimiting(AuthRateLimits.Policy)]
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
    [ProducesResponseType<TokenResponse>(200)]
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
        // Cevap "kullanıcı yok" ile birebir aynı (aynı mesaj, aynı süre): farklı bir cevap (429 gibi)
        // "bu e-posta kayıtlı" bilgisini sızdırırdı, çünkü kayıtsız e-posta hiç kilitlenmez.
        if (user.IsLockedOut(now))
        {
            passwordHasher.VerifyHashedPassword(null!, DummyHash, request.Password);
            return Unauthorized("Invalid email or password.");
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
