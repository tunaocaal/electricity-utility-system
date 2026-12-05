namespace Kcetas.Billing.Domain;

// Hedef sistem (gereksinim 6.2.1).
public enum IntegrationTarget
{
    GibEInvoice,   // GİB e-Fatura (kurumsal alıcı)
    GibEArchive,   // GİB e-Arşiv (bireysel alıcı)
    Erp            // muhasebe / ERP
}

public enum OutboxMessageKind
{
    InvoiceIssued,     // fatura onaylandı: gönder
    InvoiceCancelled   // gönderilmiş fatura iptal edildi: iptal bildirimi gönder
}

public enum OutboxStatus
{
    Pending,             // gönderilecek (ilk deneme ya da tekrar)
    Sent,                // karşı taraf kabul etti
    ManualIntervention,  // kalıcı hata ya da deneme hakkı bitti: bir insan bakmalı
    Skipped              // gönderilmeden gerek kalmadı (örn. fatura gönderilmeden iptal edildi)
}

// Outbox kaydı: "şu faturayı şu sisteme gönder" isteği. Faturanın onayıyla AYNI transaction'da yazılır:
// fatura onaylanıp gönderim isteği kaybolamaz, gönderim isteği olup fatura onaysız kalamaz.
// Gönderimi arka plan işçisi (OutboxDispatcher) yapar; hata olursa artan bekleme süresiyle tekrar dener.
public sealed class OutboxMessage
{
    public const int DefaultMaxAttempts = 5;   // gereksinim ENT-03: asıl değer parametre tablosunda (integration.outbox_max_attempts)
    public static readonly TimeSpan FirstRetryDelay = TimeSpan.FromSeconds(10);

    public Guid Id { get; private set; }
    public Guid InvoiceId { get; private set; }
    public IntegrationTarget Target { get; private set; }
    public OutboxMessageKind Kind { get; private set; }

    // ENT-01: aynı fatura + hedef + olay için tek kayıt (unique). Karşı tarafa da gönderilir; aynı anahtarla
    // gelen ikinci istek orada da mükerrer sayılır.
    public string IdempotencyKey { get; private set; } = "";

    // ENT-02: her gönderim bununla loglanır; karşı tarafın loglarında da aynı Id görünür.
    public Guid CorrelationId { get; private set; }

    // Gönderilecek belge (JSON). ENT-04: kimlik numarası gibi kişisel veri İÇERMEZ.
    public string Payload { get; private set; } = "";

    public OutboxStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTimeOffset NextAttemptAt { get; private set; }
    public DateTimeOffset? LastAttemptAt { get; private set; }
    public string? LastErrorCode { get; private set; }
    public string? LastErrorMessage { get; private set; }
    public string? ExternalReference { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }

    private OutboxMessage() { }

    public static OutboxMessage Create(Guid invoiceId, IntegrationTarget target, OutboxMessageKind kind, string payload, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(payload);

        return new OutboxMessage
        {
            Id = Guid.CreateVersion7(),
            InvoiceId = invoiceId,
            Target = target,
            Kind = kind,
            IdempotencyKey = $"{invoiceId:N}:{target}:{kind}",
            CorrelationId = Guid.NewGuid(),
            Payload = payload,
            Status = OutboxStatus.Pending,
            NextAttemptAt = now,
            CreatedAt = now
        };
    }

    public bool IsGib => Target is IntegrationTarget.GibEInvoice or IntegrationTarget.GibEArchive;

    public void MarkSent(string externalReference, DateTimeOffset now)
    {
        EnsurePending();
        AttemptCount++;
        LastAttemptAt = now;
        Status = OutboxStatus.Sent;
        SentAt = now;
        ExternalReference = externalReference;
        LastErrorCode = null;
        LastErrorMessage = null;
    }

    // transient: geçici hata (zaman aşımı, servis kapalı) -> tekrar dene. Kalıcı (şema hatası, alıcı yok)
    // tekrar denemekle düzelmez -> doğrudan manuel müdahale.
    public void MarkFailed(string errorCode, string errorMessage, bool transient, DateTimeOffset now, int maxAttempts = DefaultMaxAttempts)
    {
        EnsurePending();
        AttemptCount++;
        LastAttemptAt = now;
        LastErrorCode = errorCode;
        LastErrorMessage = errorMessage.Length > 500 ? errorMessage[..500] : errorMessage;

        if (!transient || AttemptCount >= maxAttempts)
        {
            Status = OutboxStatus.ManualIntervention;
            return;
        }

        // Üstel bekleme: 10 sn, 20 sn, 40 sn, 80 sn... Karşı taraf zorlanıyorsa üstüne yüklenmeyelim.
        NextAttemptAt = now + FirstRetryDelay * Math.Pow(2, AttemptCount - 1);
    }

    // Bir yetkili sorunu giderdi (örn. alıcı bilgisini düzeltti): baştan dene.
    public void Requeue(DateTimeOffset now)
    {
        if (Status != OutboxStatus.ManualIntervention)
        {
            throw new InvalidOperationException($"Only a message waiting for manual intervention can be retried (status: {Status}).");
        }

        Status = OutboxStatus.Pending;
        AttemptCount = 0;
        NextAttemptAt = now;
    }

    // Gönderilmeden gereksiz kaldı.
    public void Skip()
    {
        if (Status is OutboxStatus.Pending or OutboxStatus.ManualIntervention) Status = OutboxStatus.Skipped;
    }

    private void EnsurePending()
    {
        if (Status != OutboxStatus.Pending)
        {
            throw new InvalidOperationException($"Message is {Status}, not pending.");
        }
    }
}
