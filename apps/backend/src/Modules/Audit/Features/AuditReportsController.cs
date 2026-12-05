using Kcetas.Audit.Infrastructure.Persistence;
using Kcetas.Auth.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Audit.Features;

// Report 11.2-9: critical operations report. Inserts / updates / deletes per table in the period, and the most
// active users. GET /reports/audit?from=&to=
[ApiController]
[Route("reports/audit")]
[Authorize(Policy = AuthPolicies.ViewAuditLog)]
public class AuditReportsController(AuditDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var f = from ?? today.AddDays(-7);
        var t = to ?? today.AddDays(1);
        var start = new DateTimeOffset(f.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var end = new DateTimeOffset(t.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

        var entries = db.Entries.Where(x => x.OccurredAt >= start && x.OccurredAt < end);

        var byTable = await entries.GroupBy(x => new { x.Schema, x.Table, x.Action })
            .Select(g => new { Table = g.Key.Schema + "." + g.Key.Table, Action = g.Key.Action.ToString(), Count = g.Count() })
            .OrderByDescending(x => x.Count).ToListAsync(ct);

        var byUser = await entries.Where(x => x.UserId != null).GroupBy(x => x.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).Take(20).ToListAsync(ct);

        var systemChanges = await entries.CountAsync(x => x.UserId == null, ct);

        return Ok(new { From = f, To = t, ByTableAndAction = byTable, TopUsers = byUser, SystemOrAnonymousChanges = systemChanges });
    }
}
