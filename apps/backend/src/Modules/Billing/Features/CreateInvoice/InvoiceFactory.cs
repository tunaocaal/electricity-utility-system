using Kcetas.Settings.Contracts;
using Kcetas.Billing.Domain;
using Kcetas.Billing.Infrastructure.Persistence;
using Kcetas.Meters.Contracts;
using Kcetas.Subscriptions.Contracts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kcetas.Billing.Features.CreateInvoice;

public enum InvoiceFailure
{
    None,
    SubscriptionNotFound,
    NotBillable,
    PendingInvoice,        // an invoice is waiting for approval
    NoStartReading,
    PendingReading,        // a reading in the period is waiting for review
    NoNewReading,
    NoTariff
}

public sealed record InvoiceResult(Invoice? Invoice, InvoiceFailure Failure, string? Message)
{
    public static InvoiceResult Fail(InvoiceFailure failure, string message) => new(null, failure, message);
}

// Calculates and saves a contract's next period invoice. In one place so that manual creation (POST /invoices) and
// the closing invoice (when the final reading work order completes) run the same rules.
// || Period: the APPROVED readings after the reading where the previous invoice ended (for the first invoice, the
// contract's start reading). Consumption = the sum of their consumption. No invoice while a reading awaits review.
public sealed class InvoiceFactory(
    BillingDbContext db,
    ISubscriptionsForBilling subscriptions,
    IMeterReadings meterReadings,
    ISystemParameters parameters,
    TimeProvider clock)
{
    // until: the end of the period for a closing invoice (including the moment of the last reading). When
    // omitted: readings up to the end date for a terminated contract, up to the latest reading for an
    // active one.
    public async Task<InvoiceResult> CreateAsync(Guid subscriptionId, Guid userId, DateTimeOffset? until, CancellationToken ct)
    {
        var subscription = await subscriptions.FindAsync(subscriptionId, ct);

        if (subscription is null)
            return InvoiceResult.Fail(InvoiceFailure.SubscriptionNotFound, "Subscription not found.");

        if (!subscription.CanBeBilled)
            return InvoiceResult.Fail(InvoiceFailure.NotBillable, $"A subscription that is {subscription.Status} and never activated cannot be billed.");

        if (await db.Invoices.AnyAsync(x => x.SubscriptionId == subscriptionId && x.Status == InvoiceStatus.Calculated, ct))
            return InvoiceResult.Fail(InvoiceFailure.PendingInvoice, "The subscription has an invoice waiting for approval. Approve or cancel it first.");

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
                return InvoiceResult.Fail(InvoiceFailure.NoStartReading, "The subscription has no start reading to bill from.");

            periodStart = startReading.ReadAt;
        }

        var readings = await meterReadings.ListAtPointAfterAsync(subscription.ConsumptionPointId, periodStart, ct);

        if (until is { } u)
        {
            readings = readings.Where(r => r.ReadAt <= u).ToList();
        }
        else if (subscription.EndDate is { } endDate)
        {
            // Terminated contract: readings after the end date belong to the next subscriber.
            var endExclusive = new DateTimeOffset(endDate.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            readings = readings.Where(r => r.ReadAt < endExclusive).ToList();
        }

        if (readings.Any(r => r.Status == "PendingReview"))
            return InvoiceResult.Fail(InvoiceFailure.PendingReading, "There is a reading pending review in this period. Approve or reject it first.");

        var valid = readings.Where(r => r.Status == "Approved" && r.Value is not null).ToList();

        if (valid.Count == 0)
            return InvoiceResult.Fail(InvoiceFailure.NoNewReading, "There is no new approved reading to bill since the last invoice.");

        var periodEnd = valid[^1].ReadAt;
        var consumption = valid.Sum(r => r.Consumption ?? 0);

        var periodEndDate = DateOnly.FromDateTime(periodEnd.UtcDateTime);
        var tariff = await db.TariffRates
            .Where(x => x.ConsumerGroup == subscription.ConsumerGroup && x.ValidFrom <= periodEndDate)
            .OrderByDescending(x => x.ValidFrom)
            .FirstOrDefaultAsync(ct);

        if (tariff is null)
            return InvoiceResult.Fail(InvoiceFailure.NoTariff, $"There is no tariff for {subscription.ConsumerGroup} valid on {periodEndDate:yyyy-MM-dd}.");

        var now = clock.GetUtcNow();
        var subject = new InvoiceSubject(
            subscription.SubscriptionId, subscription.Number, subscription.SubscriberId, subscription.SubscriberName,
            subscription.ConsumptionPointId, subscription.UniqueCode, subscription.SubscriberIsCorporate);

        // Unbilled service charges (e.g. the reconnection fee) go into this invoice as separate lines.
        var charges = await db.ServiceCharges
            .Where(x => x.SubscriptionId == subscriptionId && x.BilledInvoiceId == null)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

        var invoice = Invoice.Create(
            subject, periodStart, periodEnd, consumption, valid.Select(r => r.ReadingId).ToList(), tariff,
            charges.Select(c => new ExtraCharge(c.Id, c.Description, c.Amount)).ToList(),
            DateOnly.FromDateTime(now.UtcDateTime), (await parameters.GetAsync(ct)).DueDays, userId, now);

        db.Invoices.Add(invoice);

        // Same DbContext: the charges' "billed" mark is in the same transaction as the invoice.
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
            db.ChangeTracker.Clear();
            return InvoiceResult.Fail(InvoiceFailure.PendingInvoice, "The subscription has an invoice waiting for approval. Approve or cancel it first.");
        }

        return new InvoiceResult(invoice, InvoiceFailure.None, null);
    }
}
