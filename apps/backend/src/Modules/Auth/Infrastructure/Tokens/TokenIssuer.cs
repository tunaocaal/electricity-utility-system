using System.Security.Claims;
using System.Text;
using Kcetas.Auth.Contracts;
using Kcetas.Auth.Domain;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Kcetas.Auth.Infrastructure.Tokens;

// Giriş yapan kullanıcıya JWT (erişim token'ı) üretir.
// Token = "bu kişi şu kullanıcıdır" bilgisi + JWT_SECRET ile atılmış imza.
// İmza sayesinde token'ın içi değiştirilirse API bunu fark eder ve reddeder.
public sealed class TokenIssuer
{
    public const string Issuer = "kcetas-api";     // token'ı kim üretti
    public const string Audience = "kcetas-api";   // token kimin için
    // Kısa: çalınırsa zarar süresi sınırlı. Süresi bitince istemci refresh token ile yenisini alır.
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    // Token'daki claim adları; doğrulama tarafı da bunları kullanır (bkz. AuthModule).
    public const string RoleClaim = "role";

    // HMAC-SHA256 için en az 256 bit (32 bayt) anahtar gerekir.
    public const int MinSecretLength = 32;

    private readonly SigningCredentials _credentials;
    private readonly TimeProvider _clock;

    public TokenIssuer(string secret, TimeProvider clock)
    {
        if (Encoding.UTF8.GetByteCount(secret) < MinSecretLength)
        {
            throw new InvalidOperationException($"JWT_SECRET must be at least {MinSecretLength} characters.");
        }

        _credentials = new SigningCredentials(CreateKey(secret), SecurityAlgorithms.HmacSha256);
        _clock = clock;
    }

    // Aynı anahtar token'ı doğrularken de lazım (bkz. AuthModule).
    public static SymmetricSecurityKey CreateKey(string secret) => new(Encoding.UTF8.GetBytes(secret));

    public IssuedToken Issue(Guid userId, string email, UserRole role)
    {
        var now = _clock.GetUtcNow();
        var expiresAt = now.Add(Lifetime);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Subject = new ClaimsIdentity(
            [
                // "sub" = kullanıcının kimliği: token'ı getiren her istekte buradan okuyacağız.
                new Claim(AuthClaims.UserId, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, email),
                // [Authorize(Roles = ...)] bu claim'e bakar.
                new Claim(RoleClaim, role.ToString())
            ]),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _credentials
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);

        return new IssuedToken(token, expiresAt);
    }
}

public sealed record IssuedToken(string AccessToken, DateTimeOffset ExpiresAt);
