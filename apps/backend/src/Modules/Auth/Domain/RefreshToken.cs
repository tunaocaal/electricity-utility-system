namespace Kcetas.Auth.Domain;

// Long-lived "session key". The access token (JWT) is short-lived (15 min); when it expires the
// client sends this to POST /auth/refresh and gets a new pair without the user typing the
// password again. The database stores the SHA-256 digest, not the token itself: a leaked table
// is useless.
public sealed class RefreshToken
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = "";
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }

    // Set = revoked (used, signed out, or found to be stolen).
    public DateTimeOffset? RevokedAt { get; private set; }

    private RefreshToken() { }

    public static RefreshToken Create(Guid userId, string tokenHash, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);

        return new RefreshToken
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            TokenHash = tokenHash,
            CreatedAt = now,
            ExpiresAt = now.Add(Lifetime)
        };
    }

    public bool IsRevoked => RevokedAt is not null;

    public bool IsExpired(DateTimeOffset now) => now >= ExpiresAt;

    public void Revoke(DateTimeOffset now)
    {
        // If already revoked, keep the first revocation time.
        RevokedAt ??= now;
    }
}
