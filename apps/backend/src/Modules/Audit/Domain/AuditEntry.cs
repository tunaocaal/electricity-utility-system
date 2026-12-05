namespace Kcetas.Audit.Domain;

public enum AuditAction
{
    Added,
    Modified,
    Deleted
}

// One change of one record (requirements GUV-REQ-02, 4.1.3, 7.2): who, when, from where, which
// table and record, which field changed from what to what. Append-only: never updated or deleted.
public sealed class AuditEntry
{
    public Guid Id { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    // The user who made the change (signed in); null for background workers / system operations.
    public Guid? UserId { get; private set; }
    public string? IpAddress { get; private set; }

    // Links every change made in the same HTTP request (ASP.NET Core trace id).
    public string? TraceId { get; private set; }

    public string Schema { get; private set; } = "";      // module (subscriptions, billing...)
    public string Table { get; private set; } = "";
    public string EntityId { get; private set; } = "";
    public AuditAction Action { get; private set; }

    // JSON: on insert { field: value }, on update { field: { old, new } }, on delete { field: old value }.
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
