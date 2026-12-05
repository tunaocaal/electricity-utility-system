using Kcetas.Auth.Contracts;
using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Meters.Features.Reports;

// Rapor 11.2-2: okumalar, okunamayan sayaçlar ve nedenleri, anomaliler (RAP-REQ-01/02).
// GET /reports/readings?from=2026-12-01&to=2027-01-01
[ApiController]
[Route("reports/readings")]
[Authorize(Policy = AuthPolicies.ViewReports)]
public class ReadingReportsController(MetersDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        var (start, end) = Period(from, to);
        var readings = db.MeterReadings.Where(x => x.ReadAt >= start && x.ReadAt < end);

        var byStatus = await readings.GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() }).ToListAsync(ct);

        var unreadable = await readings.Where(x => x.UnreadableReason != null).GroupBy(x => x.UnreadableReason)
            .Select(g => new { Reason = g.Key!.Value.ToString(), Count = g.Count() }).ToListAsync(ct);

        var anomalies = await readings.CountAsync(x => x.IsAnomaly, ct);

        var meters = await db.Meters.GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() }).ToListAsync(ct);

        return Ok(new { From = start, To = end, ReadingsByStatus = byStatus, UnreadableByReason = unreadable, Anomalies = anomalies, MetersByStatus = meters });
    }

    // Varsayılan dönem: içinde bulunulan ay.
    internal static (DateTimeOffset Start, DateTimeOffset End) Period(DateOnly? from, DateOnly? to)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var f = from ?? new DateOnly(today.Year, today.Month, 1);
        var t = to ?? f.AddMonths(1);
        return (new DateTimeOffset(f.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero), new DateTimeOffset(t.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
    }
}
