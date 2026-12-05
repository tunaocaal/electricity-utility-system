using System.Text.Json;

namespace Kcetas.Billing.Domain;

// Bir fatura olayı için hangi sistemlere hangi mesajların gideceği (gereksinim 6.2.1).
public static class InvoiceOutbox
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // Onay: GİB'e (alıcı kurumsalsa e-Fatura, bireyselse e-Arşiv) + ERP'ye.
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

    // İptal (FAT-REQ-04): GÖNDERİLMİŞ belge değiştirilemez, karşı tarafa ayrıca iptal bildirimi gider.
    // Henüz gönderilmemiş mesajlara gerek kalmadı: atlanır.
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

    // Gönderilecek belge. ENT-04: TCKN/VKN, telefon gibi kişisel veriler BİLEREK yok; sadece faturada yazanlar.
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
