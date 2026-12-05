using Kcetas.Auth.Domain;

namespace Kcetas.Auth.Tests.Domain;

public class RefreshTokenTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_new_token_is_active_for_seven_days()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), "hash", Now);

        Assert.False(token.IsRevoked);
        Assert.False(token.IsExpired(Now.AddDays(7).AddSeconds(-1)));
        Assert.True(token.IsExpired(Now.AddDays(7)));
    }

    [Fact]
    public void Revoke_keeps_the_first_revocation_time()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), "hash", Now);

        token.Revoke(Now.AddMinutes(1));
        token.Revoke(Now.AddMinutes(5));

        Assert.True(token.IsRevoked);
        Assert.Equal(Now.AddMinutes(1), token.RevokedAt);
    }
}
