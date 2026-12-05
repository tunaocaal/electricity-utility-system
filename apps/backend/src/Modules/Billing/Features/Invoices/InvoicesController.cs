using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Billing.Domain;
using Kcetas.Billing.Infrastructure.Persistence;
using Kcetas.Meters.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Billing.Features.Invoices;

public sealed record CancelInvoiceRequest([Required, MaxLength(Invoice.CancellationReasonMaxLength)] string Reason);

// GET  /invoices?subscriptionId=&status=&page=&pageSize=
//   GET  /invoices/{id}
//   POST /invoices/{id}/approve            (Admin, billing specialist)  -> approve; readings become "billed"
//   POST /invoices/{id}/cancel  {reason}   (Admin, billing specialist)  -> cancel; readings can be billed again
[ApiController]
[Route("invoices")]
[Authorize]
public class InvoicesController(BillingDbContext db, IMeterReadings meterReadings, TimeProvider clock) : ControllerBase
{
    public const int MaxPageSize = 100;

    [HttpGet]
    [ProducesResponseType<InvoicePage>(200)]
    public async Task<IActionResult> List(
        [FromQuery] Guid? subscriptionId,
        [FromQuery] InvoiceStatus? status,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, MaxPageSize)] int pageSize = 20,
        // Keyset pagination: the NextCursor of the previous response. When given, "page" is ignored. Unlike
        // OFFSET it stays fast on deep pages: the database does not read the skipped rows, it continues from the
        // index.
        [FromQuery] Guid? after = null,
        CancellationToken ct = default)
    {
        var query = db.Invoices.AsNoTracking();

        if (subscriptionId is not null) query = query.Where(x => x.SubscriptionId == subscriptionId);
        if (status is not null) query = query.Where(x => x.Status == status);

        var total = await query.CountAsync(ct);

        // Order: Id (Guid v7 = increasing by creation time), newest first. It is unique, so pages do not overlap.
        var ordered = query.OrderByDescending(x => x.Id);
        var paged = after is { } cursor
            ? ordered.Where(x => x.Id.CompareTo(cursor) < 0).Take(pageSize)
            : ordered.Skip((page - 1) * pageSize).Take(pageSize);

        var items = await paged
            .Include(x => x.Lines)
            .Include(x => x.Readings)
            .AsSplitQuery()
            .ToListAsync(ct);

        var nextCursor = items.Count == pageSize ? items[^1].Id : (Guid?)null;

        return Ok(new InvoicePage(items.Select(InvoiceResponse.From).ToList(), page, pageSize, total, nextCursor));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<InvoiceResponse>(200)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var invoice = await Load(id, tracking: false, ct);

        return invoice is null ? NotFound() : Ok(InvoiceResponse.From(invoice));
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = AuthPolicies.ManageInvoices)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();

        var invoice = await Load(id, tracking: true, ct);
        if (invoice is null) return NotFound();

        if (invoice.Status != InvoiceStatus.Calculated)
        {
            return Conflict($"Only a calculated invoice can be approved (status: {invoice.Status}).");
        }

        // The order is deliberate: mark the readings first (Meters, idempotent), then approve the invoice. If
        // saving the invoice fails, approving again is safe: marking can be repeated for the same invoice.
        await meterReadings.MarkBilledAsync(invoice.Id, invoice.Readings.Select(r => r.ReadingId).ToList(), ct);

        var now = clock.GetUtcNow();
        invoice.Approve(userId, now);

        // Outbox (FAT-REQ-03): the GİB + ERP send requests are written in the SAME SaveChanges as the
        // approval, i.e. the same transaction. The background worker sends them.
        db.Outbox.AddRange(InvoiceOutbox.ForApproval(invoice, now));

        await db.SaveChangesAsync(ct);

        return Ok(InvoiceResponse.From(invoice));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = AuthPolicies.ManageInvoices)]
    public async Task<IActionResult> Cancel(Guid id, CancelInvoiceRequest request, CancellationToken ct)
    {
        var invoice = await Load(id, tracking: true, ct);
        if (invoice is null) return NotFound();

        if (invoice.Status == InvoiceStatus.Cancelled)
        {
            return Conflict("The invoice is already cancelled.");
        }

        // Unmark the readings first (only those marked for THIS invoice; idempotent), then cancel.
        await meterReadings.UnmarkBilledAsync(invoice.Id, ct);

        if (invoice.PaidAmount > 0)
        {
            return Conflict("A paid invoice cannot be cancelled.");
        }

        var now = clock.GetUtcNow();
        invoice.Cancel(request.Reason, now);

        // Service charges added to the invoice become billable again (same transaction).
        foreach (var charge in await db.ServiceCharges.Where(x => x.BilledInvoiceId == invoice.Id).ToListAsync(ct))
        {
            charge.Unbill(invoice.Id);
        }

        // FAT-REQ-04: a sent document cannot be changed; a cancellation notice is queued for the
        // other side. Messages not yet sent are skipped. Same transaction as the cancellation.
        var messages = await db.Outbox.Where(x => x.InvoiceId == invoice.Id).ToListAsync(ct);
        db.Outbox.AddRange(InvoiceOutbox.ForCancellation(invoice, messages, now));

        await db.SaveChangesAsync(ct);

        return Ok(InvoiceResponse.From(invoice));
    }

    private Task<Invoice?> Load(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? db.Invoices : db.Invoices.AsNoTracking();

        return query
            .Include(x => x.Lines)
            .Include(x => x.Readings)
            .Include(x => x.Payments)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }
}

public sealed record InvoicePage(IReadOnlyList<InvoiceResponse> Items, int Page, int PageSize, int Total, Guid? NextCursor = null);
