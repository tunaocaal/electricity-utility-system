using Kcetas.Auth.Contracts;
using Kcetas.WorkOrders.Domain;
using Kcetas.WorkOrders.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.WorkOrders.Features.Reports;

// Reports 11.2-3 and 11.2-7: work order status and field staff performance. GET
// /reports/work-orders?from=&to=
[ApiController]
[Route("reports/work-orders")]
[Authorize(Policy = AuthPolicies.ViewReports)]
public class WorkOrderReportsController(WorkOrdersDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var f = from ?? new DateOnly(today.Year, today.Month, 1);
        var t = to ?? f.AddMonths(1);
        var start = new DateTimeOffset(f.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var end = new DateTimeOffset(t.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

        var created = db.WorkOrders.Where(x => x.CreatedAt >= start && x.CreatedAt < end);

        var byTypeAndStatus = await created.GroupBy(x => new { x.Type, x.Status })
            .Select(g => new { Type = g.Key.Type.ToString(), Status = g.Key.Status.ToString(), Count = g.Count() })
            .ToListAsync(ct);

        // Currently open (regardless of the period): unassigned / assigned / in the field.
        var open = await db.WorkOrders
            .Where(x => x.Status == WorkOrderStatus.Open || x.Status == WorkOrderStatus.Assigned || x.Status == WorkOrderStatus.InProgress)
            .GroupBy(x => x.Status).Select(g => new { Status = g.Key.ToString(), Count = g.Count() }).ToListAsync(ct);

        // Staff performance: jobs finished in the period, failures, average time in the field (minutes).
        var finished = await db.WorkOrders
            .Where(x => x.FinishedAt >= start && x.FinishedAt < end && x.AssignedToUserId != null
                        && (x.Status == WorkOrderStatus.Completed || x.Status == WorkOrderStatus.Failed))
            .Select(x => new { x.AssignedToUserId, x.Status, x.StartedAt, x.FinishedAt })
            .ToListAsync(ct);

        var performance = finished
            .GroupBy(x => x.AssignedToUserId)
            .Select(g => new
            {
                UserId = g.Key,
                Completed = g.Count(x => x.Status == WorkOrderStatus.Completed),
                Failed = g.Count(x => x.Status == WorkOrderStatus.Failed),
                AverageMinutesOnSite = Math.Round(g.Where(x => x.StartedAt != null)
                    .Select(x => (x.FinishedAt!.Value - x.StartedAt!.Value).TotalMinutes).DefaultIfEmpty(0).Average(), 1)
            })
            .OrderByDescending(x => x.Completed)
            .ToList();

        return Ok(new { From = start, To = end, ByTypeAndStatus = byTypeAndStatus, OpenNow = open, TechnicianPerformance = performance });
    }
}
