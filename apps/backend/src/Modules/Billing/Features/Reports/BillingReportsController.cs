using Kcetas.Settings.Contracts;
using Kcetas.Auth.Contracts;
using Kcetas.Billing.Domain;
using Kcetas.Billing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Billing.Features.Reports;

// Reports 11.2-4, 5, 6, 8:
//   GET /reports/billing?from=&to=                 -> consumption, amount, collections, printed/not printed per period
//   GET /reports/billing/disconnection-candidates  -> disconnection candidates because of debt
//   GET /reports/billing/integrations              -> integration errors and retry status
[ApiController]
[Route("reports/billing")]
[Authorize(Policy = AuthPolicies.ViewReports)]
public class BillingReportsController(BillingDbContext db, ISystemParameters parameters, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Period([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var f = from ?? new DateOnly(today.Year, 1, 1);
        var t = to ?? today.AddDays(1);

        var approved = db.Invoices.Where(x => x.Status == InvoiceStatus.Approved && x.IssueDate >= f && x.IssueDate < t);

        // Per month: invoice count, kWh, amount, collected.
        var byMonth = await approved
            .GroupBy(x => new { x.IssueDate.Year, x.IssueDate.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Invoices = g.Count(),
                ConsumptionKwh = g.Sum(x => x.ConsumptionKwh),
                Total = g.Sum(x => x.Total),
                Collected = g.Sum(x => x.PaidAmount)
            })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .ToListAsync(ct);

        var printed = await approved.CountAsync(x => db.InvoicePrints.Any(p => p.InvoiceId == x.Id), ct);
        var total = await approved.CountAsync(ct);

        return Ok(new { From = f, To = t, ByMonth = byMonth, Printed = printed, NotPrinted = total - printed });
    }

    [HttpGet("disconnection-candidates")]
    public async Task<IActionResult> DisconnectionCandidates([FromQuery] int take = 100, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

        var candidates = await db.Invoices
            .Where(x => x.Status == InvoiceStatus.Approved && x.PaymentStatus != PaymentStatus.Paid && x.DueDate < today)
            .GroupBy(x => new { x.SubscriptionId, x.SubscriptionNumber, x.SubscriberName, x.UniqueCode })
            .Select(g => new
            {
                g.Key.SubscriptionId,
                g.Key.SubscriptionNumber,
                g.Key.SubscriberName,
                g.Key.UniqueCode,
                OverdueInvoices = g.Count(),
                OverdueAmount = g.Sum(x => x.Total - x.PaidAmount),
                OldestDueDate = g.Min(x => x.DueDate),
                WarningSentAt = g.Min(x => x.DisconnectionWarningSentAt)
            })
            .OrderByDescending(x => x.OverdueAmount)
            .Take(Math.Clamp(take, 1, 1000))
            .ToListAsync(ct);

        var waitDays = (await parameters.GetAsync(ct)).DisconnectionWaitBusinessDays;

        return Ok(candidates.Select(c => new
        {
            c.SubscriptionId, c.SubscriptionNumber, c.SubscriberName, c.UniqueCode, c.OverdueInvoices, c.OverdueAmount,
            c.OldestDueDate, c.WarningSentAt,
            DisconnectionAllowedFrom = c.WarningSentAt is { } w
                ? BillingRules.AddBusinessDays(DateOnly.FromDateTime(w.UtcDateTime), waitDays)
                : (DateOnly?)null
        }));
    }

    [HttpGet("integrations")]
    public async Task<IActionResult> Integrations(CancellationToken ct)
    {
        var byTargetAndStatus = await db.Outbox.GroupBy(x => new { x.Target, x.Status })
            .Select(g => new { Target = g.Key.Target.ToString(), Status = g.Key.Status.ToString(), Count = g.Count() })
            .ToListAsync(ct);

        var errors = await db.Outbox.Where(x => x.LastErrorCode != null).GroupBy(x => x.LastErrorCode)
            .Select(g => new { ErrorCode = g.Key, Count = g.Count() }).ToListAsync(ct);

        var needsAttention = await db.Outbox.Where(x => x.Status == OutboxStatus.ManualIntervention)
            .OrderBy(x => x.CreatedAt).Take(50)
            .Select(x => new { x.Id, x.InvoiceId, Target = x.Target.ToString(), x.AttemptCount, x.LastErrorCode, x.LastErrorMessage, x.LastAttemptAt })
            .ToListAsync(ct);

        return Ok(new { ByTargetAndStatus = byTargetAndStatus, ErrorsByCode = errors, NeedsManualIntervention = needsAttention });
    }
}
