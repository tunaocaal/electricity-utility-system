using Kcetas.Auth.Domain;
using Kcetas.Auth.Infrastructure.Persistence;
using Kcetas.Auth.Infrastructure.Tokens;

namespace Kcetas.Auth.Features;

// Login ve refresh'in ortak işi: kullanıcıya yeni bir access + refresh token çifti ver.
public sealed class Sessions(AuthDbContext db, TokenIssuer tokenIssuer, TimeProvider clock)
{
    // Refresh token'ı DbContext'e ekler; kaydetmek (SaveChangesAsync) çağıranın işi,
    // böylece "eskisini iptal et + yenisini ekle" tek bir kayıtta olur.
    public TokenResponse Start(User user)
    {
        var access = tokenIssuer.Issue(user.Id, user.Email, user.Role);

        var refreshValue = RefreshTokenValues.Generate();
        var refresh = RefreshToken.Create(user.Id, RefreshTokenValues.Hash(refreshValue), clock.GetUtcNow());

        db.RefreshTokens.Add(refresh);

        return new TokenResponse(access.AccessToken, access.ExpiresAt, refreshValue, refresh.ExpiresAt);
    }
}
