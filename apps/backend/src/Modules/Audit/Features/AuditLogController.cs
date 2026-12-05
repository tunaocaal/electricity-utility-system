using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Kcetas.Audit.Domain;
using Kcetas.Audit.Infrastructure.Persistence;
using Kcetas.Auth.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Audit.Features;

public sealed record AuditEntryResponse(
    Guid Id, DateTimeOffset OccurredAt, Guid? UserId, string? IpAddress, string? TraceId,
    string Schema, string Table, string EntityId, AuditAction Action, JsonElement Changes);

// GET /audit-logs?schema=subscriptions&table=subscriptions&entityId=...&userId=...&from=...&to=...
// Bir kaydın tüm geçmişi ya da bir kullanıcının işlemleri (Admin, denetçi).
[ApiController]
[Route("audit-logs")]
[Authorize(Policy = AuthPolicies.ViewAuditLog)]
public class AuditLogController(AuditDbContext db) : ControllerBase
{
    public const int MaxPageSize = 200;

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery, MaxLength(64)] string? schema,
        [FromQuery, MaxLength(64)] string? table,
        [FromQuery, MaxLength(200)] string? entityId,
        [FromQuery] Guid? userId,
        [FromQuery] AuditAction? action,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, MaxPageSize)] int pageSize = 50,
        CancellationToken ct = default)
    {
        var query = db.Entries.AsNoTracking();

        if (schema is not null) query = query.Where(x => x.Schema == schema);
        if (table is not null) query = query.Where(x => x.Table == table);
        if (entityId is not null) query = query.Where(x => x.EntityId == entityId);
        if (userId is not null) query = query.Where(x => x.UserId == userId);
        if (action is not null) query = query.Where(x => x.Action == action);
        if (from is not null) query = query.Where(x => x.OccurredAt >= from);
        if (to is not null) query = query.Where(x => x.OccurredAt < to);

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        return Ok(new
        {
            Items = items.Select(e => new AuditEntryResponse(
                e.Id, e.OccurredAt, e.UserId, e.IpAddress, e.TraceId, e.Schema, e.Table, e.EntityId, e.Action,
                JsonDocument.Parse(e.Changes).RootElement)),
            Page = page,
            PageSize = pageSize,
            Total = total
        });
    }
}
