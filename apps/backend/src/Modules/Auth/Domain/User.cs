namespace Kcetas.Auth.Domain;

// Sisteme giriş yapan personel. Şimdilik sadece e-posta + şifre; rol vb. sonra eklenecek.
public sealed class User
{
    public const int EmailMaxLength = 256;

    public Guid Id { get; private set; }
    public string Email { get; private set; } = "";

    // Şifrenin kendisi ASLA saklanmaz; sadece tek yönlü özeti (hash).
    public string PasswordHash { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }

    // Sadece EF Core için.
    private User() { }

    public static User Create(string email, string passwordHash, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        // E-posta büyük/küçük harf duyarsız: Ali@x.com ile ali@x.com aynı kişi.
        email = email.Trim().ToLowerInvariant();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(email.Length, EmailMaxLength, nameof(email));

        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        return new User
        {
            // Zamana göre sıralı Guid.
            Id = Guid.CreateVersion7(),
            Email = email,
            PasswordHash = passwordHash,
            CreatedAt = now
        };
    }
}
