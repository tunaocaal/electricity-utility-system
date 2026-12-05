namespace Kcetas.Audit.Domain;

public enum AuditAction
{
    Added,
    Modified,
    Deleted
}

// Bir kaydın bir değişikliği (gereksinim GUV-REQ-02, 4.1.3, 7.2): kim, ne zaman, nereden,
// hangi tabloda hangi kayıtta, hangi alan neyken ne oldu. Sadece eklenir; değiştirilmez, silinmez.
public sealed class AuditEntry
{
    public Guid Id { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    // İşlemi yapan (giriş yapmış kullanıcı); arka plan işçisi / sistem işlemlerinde null.
    public Guid? UserId { get; private set; }
    public string? IpAddress { get; private set; }

    // Aynı HTTP isteğindeki tüm değişiklikleri birbirine bağlar (ASP.NET Core trace id).
    public string? TraceId { get; private set; }

    public string Schema { get; private set; } = "";      // modül (subscriptions, billing...)
    public string Table { get; private set; } = "";
    public string EntityId { get; private set; } = "";
    public AuditAction Action { get; private set; }

    // JSON: eklemede { alan: değer }, güncellemede { alan: { old, new } }, silmede { alan: eski değer }.
    public string Changes { get; private set; } = "{}";

    private AuditEntry() { }

    public static AuditEntry Create(
        DateTimeOffset occurredAt, Guid? userId, string? ipAddress, string? traceId,
        string schema, string table, string entityId, AuditAction action, string changes) => new()
    {
        Id = Guid.CreateVersion7(),
        OccurredAt = occurredAt,
        UserId = userId,
        IpAddress = ipAddress,
        TraceId = traceId,
        Schema = schema,
        Table = table,
        EntityId = entityId,
        Action = action,
        Changes = changes
    };
}
