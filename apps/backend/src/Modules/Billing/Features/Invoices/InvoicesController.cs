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

//   GET  /invoices?subscriptionId=&status=&page=&pageSize=
//   GET  /invoices/{id}
//   POST /invoices/{id}/approve            (Admin, faturalama uzmanı)  -> onay; okumalar "faturaya aktarıldı"
//   POST /invoices/{id}/cancel  {reason}   (Admin, faturalama uzmanı)  -> iptal; okumalar yeniden faturalanabilir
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
        CancellationToken ct = default)
    {
        var query = db.Invoices.AsNoTracking();

        if (subscriptionId is not null) query = query.Where(x => x.SubscriptionId == subscriptionId);
        if (status is not null) query = query.Where(x => x.Status == status);

        var total = await query.CountAsync(ct);

        var items = await query
            .Include(x => x.Lines)
            .Include(x => x.Readings)
            // Include + sayfalama: sırayı belirleyen benzersiz bir anahtar olmalı (yoksa sayfalar karışabilir).
            .OrderByDescending(x => x.PeriodEndAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsSplitQuery()
            .ToListAsync(ct);

        return Ok(new InvoicePage(items.Select(InvoiceResponse.From).ToList(), page, pageSize, total));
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

        // Sıra bilerek böyle: önce okumaları işaretle (Meters, idempotent), sonra faturayı onayla.
        // Fatura kaydı patlarsa tekrar "onayla" demek güvenli: işaretleme aynı fatura için tekrar edilebilir.
        await meterReadings.MarkBilledAsync(invoice.Id, invoice.Readings.Select(r => r.ReadingId).ToList(), ct);

        var now = clock.GetUtcNow();
        invoice.Approve(userId, now);

        // Outbox (FAT-REQ-03): GİB + ERP gönderim istekleri faturanın onayıyla AYNI SaveChanges'te, yani
        // aynı transaction'da yazılır. Gönderimi arka plan işçisi yapar.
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

        // Önce okumaların işaretini kaldır (sadece BU faturaya işaretli olanlar; idempotent), sonra iptal et.
        await meterReadings.UnmarkBilledAsync(invoice.Id, ct);

        if (invoice.PaidAmount > 0)
        {
            return Conflict("A paid invoice cannot be cancelled.");
        }

        var now = clock.GetUtcNow();
        invoice.Cancel(request.Reason, now);

        // Faturaya eklenmiş hizmet bedelleri yeniden faturalanabilir olsun (aynı transaction).
        foreach (var charge in await db.ServiceCharges.Where(x => x.BilledInvoiceId == invoice.Id).ToListAsync(ct))
        {
            charge.Unbill(invoice.Id);
        }

        // FAT-REQ-04: gönderilmiş belge değiştirilemez; karşı tarafa iptal bildirimi kuyruğa girer.
        // Henüz gönderilmemiş mesajlar atlanır. Fatura iptaliyle aynı transaction.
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

public sealed record InvoicePage(IReadOnlyList<InvoiceResponse> Items, int Page, int PageSize, int Total);
