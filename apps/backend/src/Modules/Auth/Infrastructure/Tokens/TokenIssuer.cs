using System.Security.Claims;
using System.Text;
using Kcetas.Auth.Contracts;
using Kcetas.Auth.Domain;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Kcetas.Auth.Infrastructure.Tokens;

// Issues a JWT (access token) for the signed-in user. Token = "this person is
// that user" + a signature made with JWT_SECRET. Thanks to the signature, the
// API notices and rejects a token whose content was changed.
public sealed class TokenIssuer
{
    public const string Issuer = "kcetas-api";     // who issued the token
    public const string Audience = "kcetas-api";   // who the token is for
    // Short: limits the damage if it is stolen. When it expires the client gets a new one with the refresh token.
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    // Claim names in the token; the validation side uses them too (see AuthModule).
    public const string RoleClaim = "role";

    // HMAC-SHA256 needs a key of at least 256 bits (32 bytes).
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

    // The same key is needed to validate the token (see AuthModule).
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
                // "sub" = the user's identity: read from here on every request that carries the token.
                new Claim(AuthClaims.UserId, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, email),
                // [Authorize(Roles = ...)] reads this claim.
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
