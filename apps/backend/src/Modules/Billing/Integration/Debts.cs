using Kcetas.Settings.Contracts;
using Kcetas.Billing.Contracts;
using Kcetas.Billing.Domain;
using Kcetas.Billing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Billing.Integration;

internal sealed class Debts(BillingDbContext db, ISystemParameters parameters, TimeProvider clock) : IDebts
{
    public async Task<DebtStatus> GetAsync(Guid subscriptionId, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

        var overdue = await db.Invoices.AsNoTracking()
            .Where(x => x.SubscriptionId == subscriptionId && x.Status == InvoiceStatus.Approved
                        && x.PaymentStatus != PaymentStatus.Paid && x.DueDate < today)
            .Select(x => new { Remaining = x.Total - x.PaidAmount, x.DisconnectionWarningSentAt })
            .ToListAsync(ct);

        if (overdue.Count == 0)
        {
            return new DebtStatus(0, 0, null, null, false, "There is no overdue debt.");
        }

        var amount = overdue.Sum(x => x.Remaining);
        var warning = overdue.Where(x => x.DisconnectionWarningSentAt != null).Min(x => x.DisconnectionWarningSentAt);

        if (warning is null)
        {
            return new DebtStatus(amount, overdue.Count, null, null, false, "No disconnection warning has been sent yet.");
        }

        var allowedFrom = BillingRules.AddBusinessDays(DateOnly.FromDateTime(warning.Value.UtcDateTime), (await parameters.GetAsync(ct)).DisconnectionWaitBusinessDays);

        return today >= allowedFrom
            ? new DebtStatus(amount, overdue.Count, warning, allowedFrom, true, null)
            : new DebtStatus(amount, overdue.Count, warning, allowedFrom, false, $"The waiting period after the warning ends on {allowedFrom:yyyy-MM-dd}.");
    }

    public Task<bool> HasUnpaidAtPointAsync(Guid consumptionPointId, CancellationToken ct) =>
        db.Invoices.AnyAsync(x => x.ConsumptionPointId == consumptionPointId && x.Status == InvoiceStatus.Approved
                                  && x.PaymentStatus != PaymentStatus.Paid, ct);
}
