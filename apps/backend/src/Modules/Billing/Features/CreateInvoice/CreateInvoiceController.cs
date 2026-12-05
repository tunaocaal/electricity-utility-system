using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Billing.Domain;
using Kcetas.Billing.Infrastructure.Persistence;
using Kcetas.Meters.Contracts;
using Kcetas.Subscriptions.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kcetas.Billing.Features.CreateInvoice;

public sealed record CreateInvoiceRequest([Required] Guid? SubscriptionId);

// POST /invoices { subscriptionId } -> sözleşmenin bir sonraki dönem faturasını hesapla ("hesaplandı").
//
// Dönem: önceki faturanın bittiği okumadan (ilk faturada sözleşmenin başlangıç endeksinden) sonraki
// ONAYLI okumalar. Tüketim = bu okumaların tüketimlerinin toplamı (sayaç değiştiyse iki sayacın
// parçaları ayrı ayrı gelir, toplamı alınır). Onay bekleyen okuma varsa fatura kesilmez.
[ApiController]
[Route("invoices")]
[Authorize]
public class CreateInvoiceController(
    BillingDbContext db,
    ISubscriptionsForBilling subscriptions,
    IMeterReadings meterReadings,
    TimeProvider clock) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateInvoiceRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var subscriptionId = request.SubscriptionId!.Value;

        // 1) Sözleşme (Subscriptions'a soru).
        var subscription = await subscriptions.FindAsync(subscriptionId, ct);

        if (subscription is null)
        {
            ModelState.AddModelError(nameof(request.SubscriptionId), "Subscription not found.");
            return ValidationProblem(ModelState);
        }

        if (!subscription.CanBeBilled)
        {
            return Conflict($"A subscription that is {subscription.Status} and never activated cannot be billed.");
        }

        if (await db.Invoices.AnyAsync(x => x.SubscriptionId == subscriptionId && x.Status == InvoiceStatus.Calculated, ct))
        {
            return Conflict("The subscription has an invoice waiting for approval. Approve or cancel it first.");
        }

        // 2) Dönem başlangıcı: son geçerli faturanın sonu, yoksa sözleşmenin başlangıç endeksi.
        var lastEnd = await db.Invoices
            .Where(x => x.SubscriptionId == subscriptionId && x.Status != InvoiceStatus.Cancelled)
            .OrderByDescending(x => x.PeriodEndAt)
            .Select(x => (DateTimeOffset?)x.PeriodEndAt)
            .FirstOrDefaultAsync(ct);

        DateTimeOffset periodStart;

        if (lastEnd is not null)
        {
            periodStart = lastEnd.Value;
        }
        else
        {
            var startReading = subscription.StartReadingId is { } startId ? await meterReadings.FindAsync(startId, ct) : null;

            if (startReading is null)
            {
                return Conflict("The subscription has no start reading to bill from.");
            }

            periodStart = startReading.ReadAt;
        }

        // 3) Dönem okumaları (Meters'a soru).
        var readings = await meterReadings.ListAtPointAfterAsync(subscription.ConsumptionPointId, periodStart, ct);

        // Feshedilmiş sözleşmenin kapanış faturası: bitiş gününden sonraki okumalar sonraki abonenindir.
        if (subscription.EndDate is { } endDate)
        {
            var endExclusive = new DateTimeOffset(endDate.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            readings = readings.Where(r => r.ReadAt < endExclusive).ToList();
        }

        // Gereksinim 3.1: onaylanmamış okuma faturaya alınmaz; dönemde bekleyen varsa dönem eksik.
        if (readings.Any(r => r.Status == "PendingReview"))
        {
            return Conflict("There is a reading pending review in this period. Approve or reject it first.");
        }

        var valid = readings.Where(r => r.Status == "Approved" && r.Value is not null).ToList();

        if (valid.Count == 0)
        {
            return Conflict("There is no new approved reading to bill since the last invoice.");
        }

        var periodEnd = valid[^1].ReadAt;
        var consumption = valid.Sum(r => r.Consumption ?? 0);

        // 4) Tarife: grubun dönem sonunda geçerli fiyatı.
        var periodEndDate = DateOnly.FromDateTime(periodEnd.UtcDateTime);
        var tariff = await db.TariffRates
            .Where(x => x.ConsumerGroup == subscription.ConsumerGroup && x.ValidFrom <= periodEndDate)
            .OrderByDescending(x => x.ValidFrom)
            .FirstOrDefaultAsync(ct);

        if (tariff is null)
        {
            return Conflict($"There is no tariff for {subscription.ConsumerGroup} valid on {periodEndDate:yyyy-MM-dd}.");
        }

        // 5) Hesapla ve kaydet.
        var now = clock.GetUtcNow();
        var subject = new InvoiceSubject(
            subscription.SubscriptionId, subscription.Number, subscription.SubscriberId, subscription.SubscriberName,
            subscription.ConsumptionPointId, subscription.UniqueCode, subscription.SubscriberIsCorporate);

        // Faturalanmamış hizmet bedelleri (örn. kesme-bağlama bedeli) bu faturaya ayrı kalem olarak girer.
        var charges = await db.ServiceCharges
            .Where(x => x.SubscriptionId == subscriptionId && x.BilledInvoiceId == null)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

        var invoice = Invoice.Create(
            subject, periodStart, periodEnd, consumption, valid.Select(r => r.ReadingId).ToList(), tariff,
            charges.Select(c => new ExtraCharge(c.Id, c.Description, c.Amount)).ToList(),
            DateOnly.FromDateTime(now.UtcDateTime), BillingRules.DueDays, userId, now);

        db.Invoices.Add(invoice);

        // Aynı DbContext: bedellerin "faturalandı" işareti faturayla aynı transaction'da.
        foreach (var charge in charges)
        {
            charge.MarkBilled(invoice.Id);
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("The subscription has an invoice waiting for approval. Approve or cancel it first.");
        }

        return Created($"/invoices/{invoice.Id}", InvoiceResponse.From(invoice));
    }
}
