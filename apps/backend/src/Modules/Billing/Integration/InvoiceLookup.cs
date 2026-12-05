using Kcetas.Billing.Contracts;
using Kcetas.Billing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Billing.Integration;

internal sealed class InvoiceLookup(BillingDbContext db) : IInvoiceLookup
{
    public async Task<InvoiceSummary?> FindAsync(Guid invoiceId, CancellationToken ct)
    {
        var invoice = await db.Invoices.AsNoTracking()
            .Where(x => x.Id == invoiceId)
            .Select(x => new { x.Id, x.Number, x.SubscriptionId, x.SubscriberId, x.Status })
            .FirstOrDefaultAsync(ct);

        return invoice is null ? null : new InvoiceSummary(invoice.Id, invoice.Number, invoice.SubscriptionId, invoice.SubscriberId, invoice.Status.ToString());
    }
}
