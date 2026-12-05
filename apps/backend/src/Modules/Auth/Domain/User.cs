namespace Kcetas.Auth.Domain;

// A staff member who signs in to the system.
public sealed class User
{
    public const int EmailMaxLength = 256;

    // After this many wrong passwords in a row the account is locked for LockoutDuration.
    public const int MaxFailedLogins = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public Guid Id { get; private set; }
    public string Email { get; private set; } = "";

    // The password itself is NEVER stored; only its one-way digest (hash).
    public string PasswordHash { get; private set; } = "";

    public UserRole Role { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    // Wrong passwords since the last successful sign-in.
    public int FailedLoginCount { get; private set; }

    // Set and in the future: the account is locked.
    public DateTimeOffset? LockoutEndsAt { get; private set; }

    // For EF Core only.
    private User() { }

    public static User Create(string email, string passwordHash, UserRole role, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        // Email is case-insensitive: Ali@x.com and ali@x.com are the same person.
        email = email.Trim().ToLowerInvariant();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(email.Length, EmailMaxLength, nameof(email));

        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        // An enum can also hold a number ((UserRole)99): check that it is a defined role.
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role));
        }

        return new User
        {
            // Time-ordered Guid.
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
            // Five attempts again once the lock expires.
            FailedLoginCount = 0;
        }
    }

    public void RecordSuccessfulLogin()
    {
        FailedLoginCount = 0;
        LockoutEndsAt = null;
    }
}
