using Kcetas.Billing.Contracts;
using Kcetas.Billing.Features.CreateInvoice;

namespace Kcetas.Billing.Integration;

internal sealed class ClosingInvoices(InvoiceFactory factory) : IClosingInvoices
{
    public async Task<ClosingInvoiceResult> CreateAsync(Guid subscriptionId, DateTimeOffset until, Guid userId, CancellationToken ct)
    {
        var result = await factory.CreateAsync(subscriptionId, userId, until, ct);
        return new ClosingInvoiceResult(result.Invoice is not null, result.Invoice?.Id, result.Message);
    }
}
