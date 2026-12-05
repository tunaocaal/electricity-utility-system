namespace Kcetas.Auth.Domain;

// Uzun ömürlü "oturum anahtarı". Access token (JWT) kısa ömürlü (15 dk); süresi bitince istemci
// bunu POST /auth/refresh'e verip yeni bir çift alır, kullanıcı tekrar şifre girmez.
// Veritabanında token'ın kendisi değil SHA-256 özeti tutulur: tablo sızsa da kullanılamaz.
public sealed class RefreshToken
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = "";
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }

    // Dolu = iptal edildi (kullanıldı, çıkış yapıldı ya da çalındığı anlaşıldı).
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
        // Zaten iptal edildiyse ilk iptal zamanı kalsın.
        RevokedAt ??= now;
    }
}
