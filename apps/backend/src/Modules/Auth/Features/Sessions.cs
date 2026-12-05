using Kcetas.Auth.Domain;
using Kcetas.Auth.Infrastructure.Persistence;
using Kcetas.Auth.Infrastructure.Tokens;

namespace Kcetas.Auth.Features;

// The shared job of login and refresh: give the user a new access + refresh token pair.
public sealed class Sessions(AuthDbContext db, TokenIssuer tokenIssuer, TimeProvider clock)
{
    // Adds the refresh token to the DbContext; saving (SaveChangesAsync) is the
    // caller's job, so "revoke the old one + add the new one" happens in a single
    // save.
    public TokenResponse Start(User user)
    {
        var access = tokenIssuer.Issue(user.Id, user.Email, user.Role);

        var refreshValue = RefreshTokenValues.Generate();
        var refresh = RefreshToken.Create(user.Id, RefreshTokenValues.Hash(refreshValue), clock.GetUtcNow());

        db.RefreshTokens.Add(refresh);

        return new TokenResponse(access.AccessToken, access.ExpiresAt, refreshValue, refresh.ExpiresAt);
    }
}
