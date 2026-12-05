using System.Text.Json;

namespace Kcetas.Billing.Domain;

// Which messages go to which systems for an invoice event (requirement 6.2.1).
public static class InvoiceOutbox
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // Approval: to GİB (e-Invoice for a corporate recipient, e-Archive for an individual) + to the ERP.
    public static IReadOnlyList<OutboxMessage> ForApproval(Invoice invoice, DateTimeOffset now)
    {
        var gib = invoice.SubscriberIsCorporate ? IntegrationTarget.GibEInvoice : IntegrationTarget.GibEArchive;
        var payload = Payload(invoice);

        return
        [
            OutboxMessage.Create(invoice.Id, gib, OutboxMessageKind.InvoiceIssued, payload, now),
            OutboxMessage.Create(invoice.Id, IntegrationTarget.Erp, OutboxMessageKind.InvoiceIssued, payload, now)
        ];
    }

    // Cancellation (FAT-REQ-04): a SENT document cannot be changed; a separate cancellation notice
    // goes to the other side. Messages not yet sent are no longer needed: they are skipped.
    public static IReadOnlyList<OutboxMessage> ForCancellation(Invoice invoice, IEnumerable<OutboxMessage> existing, DateTimeOffset now)
    {
        var created = new List<OutboxMessage>();

        foreach (var message in existing.Where(m => m.Kind == OutboxMessageKind.InvoiceIssued))
        {
            if (message.Status == OutboxStatus.Sent)
            {
                created.Add(OutboxMessage.Create(invoice.Id, message.Target, OutboxMessageKind.InvoiceCancelled,
                    JsonSerializer.Serialize(new { invoice.Number, message.ExternalReference, invoice.CancellationReason, invoice.CancelledAt }, Json),
                    now));
            }
            else
            {
                message.Skip();
            }
        }

        return created;
    }

    // The document to send. ENT-04: personal data such as the national id / tax number or phone is deliberately ABSENT; only what is printed on the invoice.
    private static string Payload(Invoice i) => JsonSerializer.Serialize(new
    {
        i.Number,
        i.IssueDate,
        i.DueDate,
        Recipient = i.SubscriberName,
        i.UniqueCode,
        i.SubscriptionNumber,
        Period = new { Start = i.PeriodStartAt, End = i.PeriodEndAt },
        i.ConsumptionKwh,
        Lines = i.Lines.OrderBy(l => l.Order).Select(l => new { l.Type, l.Description, l.Quantity, l.UnitPrice, l.Amount }),
        i.Subtotal,
        i.TaxTotal,
        i.Total,
        Currency = "TRY"
    }, Json);
}
