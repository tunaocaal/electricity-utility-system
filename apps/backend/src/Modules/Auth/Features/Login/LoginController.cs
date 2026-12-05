using Kcetas.Auth.Domain;
using Kcetas.Auth.Infrastructure.Persistence;
using Kcetas.Auth.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Features.Login;

// POST /auth/login -> 200 with a token pair (access + refresh) when email + password are correct;
// otherwise 401. After 5 wrong passwords in a row the account is locked for 15 minutes: during
// that time even the right password gets 401.
[ApiController]
[Route("auth/login")]
[EnableRateLimiting(AuthRateLimits.Policy)]
public class LoginController(
    AuthDbContext db,
    IPasswordHasher<User> passwordHasher,
    Sessions sessions,
    TimeProvider clock) : ControllerBase
{
    // Used to run a hash check even when the user does not exist. Otherwise "no such user" (no hash)
    // answers very fast and "wrong password" (hash) slowly; an attacker could time the responses and
    // learn which emails are registered.
    private static readonly string DummyHash =
        new PasswordHasher<User>().HashPassword(null!, Guid.NewGuid().ToString());

    [HttpPost]
    [ProducesResponseType<TokenResponse>(200)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        // [ApiController] already rejected empty/invalid fields before this point (see the request attributes).
        var now = clock.GetUtcNow();
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await db.Users.FirstOrDefaultAsync(x => x.Email == email, ct);

        // The SAME response whether the user does not exist or the password is
        // wrong: nobody can use the login screen to learn "is this email
        // registered?".
        if (user is null)
        {
            passwordHasher.VerifyHashedPassword(null!, DummyHash, request.Password);
            return Unauthorized("Invalid email or password.");
        }

        // When locked, do not check the password at all: the right password does not unlock the
        // account either, otherwise the lock is pointless. The response is identical to "no such
        // user" (same message, same timing): a different response (such as 429) would leak "this
        // email is registered", because an unregistered email is never locked.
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
