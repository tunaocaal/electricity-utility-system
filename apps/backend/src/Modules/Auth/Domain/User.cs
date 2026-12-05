namespace Kcetas.Auth.Domain;

// Sisteme giriş yapan personel.
public sealed class User
{
    public const int EmailMaxLength = 256;

    // Art arda bu kadar yanlış şifreden sonra hesap LockoutDuration boyunca kilitlenir.
    public const int MaxFailedLogins = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public Guid Id { get; private set; }
    public string Email { get; private set; } = "";

    // Şifrenin kendisi ASLA saklanmaz; sadece tek yönlü özeti (hash).
    public string PasswordHash { get; private set; } = "";

    public UserRole Role { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    // Son başarılı girişten bu yana yanlış şifre sayısı.
    public int FailedLoginCount { get; private set; }

    // Dolu ve gelecekteyse hesap kilitli.
    public DateTimeOffset? LockoutEndsAt { get; private set; }

    // Sadece EF Core için.
    private User() { }

    public static User Create(string email, string passwordHash, UserRole role, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        // E-posta büyük/küçük harf duyarsız: Ali@x.com ile ali@x.com aynı kişi.
        email = email.Trim().ToLowerInvariant();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(email.Length, EmailMaxLength, nameof(email));

        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        // Enum'a sayı da atanabilir ((UserRole)99): tanımlı bir rol mü diye bak.
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role));
        }

        return new User
        {
            // Zamana göre sıralı Guid.
            Id = Guid.CreateVersion7(),
            Email = email,
            PasswordHash = passwordHash,
            Role = role,
            CreatedAt = now
        };
    }

    public bool IsLockedOut(DateTimeOffset now) => LockoutEndsAt > now;

    public void RecordFailedLogin(DateTimeOffset now)
    {
        FailedLoginCount++;

        if (FailedLoginCount >= MaxFailedLogins)
        {
            LockoutEndsAt = now.Add(LockoutDuration);
            // Kilit bitince yeniden 5 hak.
            FailedLoginCount = 0;
        }
    }

    public void RecordSuccessfulLogin()
    {
        FailedLoginCount = 0;
        LockoutEndsAt = null;
    }
}
