namespace Kcetas.Billing.Domain;

// Fatura durumları (gereksinim 3.1). Entegrasyon durumları (entegrasyonda, gönderildi, hatalı)
// outbox aşamasında eklenecek.
// GİB'e (e-Fatura / e-Arşiv) gönderim durumu. Fatura onaylanınca kuyruğa girer (gereksinim 6.2).
public enum InvoiceIntegrationStatus
{
    NotQueued,  // onaylanmadı, gönderilecek bir şey yok
    Pending,    // outbox'ta bekliyor / tekrar denenecek ("entegrasyonda")
    Sent,       // GİB kabul etti ("gönderildi"): artık doğrudan değiştirilemez
    Failed      // denemeler bitti / kalıcı hata: manuel müdahale ("hatalı")
}

public enum PaymentStatus
{
    Unpaid,
    PartiallyPaid,
    Paid
}

public enum InvoiceStatus
{
    Calculated,  // hesaplandı, onay bekliyor (henüz geçerli bir borç değil)
    Approved,    // onaylandı: borç oluştu, okumalar "faturaya aktarıldı"
    Cancelled    // iptal (hatalı okuma / itiraz)
}

// Fatura: bir sözleşmenin bir dönemdeki tüketiminin bedeli.
// Dönem okumalarla tanımlanır: (PeriodStartAt, PeriodEndAt] aralığındaki onaylı okumaların tüketimi.
public sealed class Invoice
{
    public const int CancellationReasonMaxLength = 500;

    public Guid Id { get; private set; }

    // "KC2026" + 7 hane sıra (KC20260000001). Sequence'ten; kaydedilince dolar (gereksinim 6.1.1).
    public string Number { get; private set; } = null!;

    public InvoiceStatus Status { get; private set; }

    // Diğer modüllerin kayıtları (FK yok, Id + o anki değer).
    public Guid SubscriptionId { get; private set; }
    public long SubscriptionNumber { get; private set; }
    public Guid SubscriberId { get; private set; }
    public string SubscriberName { get; private set; } = "";
    public bool SubscriberIsCorporate { get; private set; }
    public Guid ConsumptionPointId { get; private set; }
    public string UniqueCode { get; private set; } = "";

    // Dönem: başlangıç okumasının anı (hariç) ile son okumanın anı (dahil).
    public DateTimeOffset PeriodStartAt { get; private set; }
    public DateTimeOffset PeriodEndAt { get; private set; }

    public decimal ConsumptionKwh { get; private set; }

    // Kullanılan tarife (fiyat değişse de bu fatura bu satıra bağlı kalır).
    public Guid TariffRateId { get; private set; }

    public decimal Subtotal { get; private set; }
    public decimal TaxTotal { get; private set; }
    public decimal Total { get; private set; }

    public DateOnly IssueDate { get; private set; }
    public DateOnly DueDate { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }

    public InvoiceIntegrationStatus IntegrationStatus { get; private set; }

    // GİB'in verdiği belge referansı (ETTN benzeri); gönderildiyse dolu.
    public string? GibReference { get; private set; }

    // Tahsilat.
    public decimal PaidAmount { get; private set; }
    public PaymentStatus PaymentStatus { get; private set; }
    public DateTimeOffset? LastPaymentAt { get; private set; }

    // Son ödeme tarihi geçince gönderilen kesme uyarısının anı (5.3: bekleme süresi buradan başlar).
    public DateTimeOffset? DisconnectionWarningSentAt { get; private set; }

    public decimal Remaining => Total - PaidAmount;

    // Onaylı, tamamı ödenmemiş ve son ödeme tarihi geçmiş.
    public bool IsOverdue(DateOnly today) => Status == InvoiceStatus.Approved && PaymentStatus != PaymentStatus.Paid && DueDate < today;

    private readonly List<Payment> _payments = [];
    public IReadOnlyList<Payment> Payments => _payments;

    private readonly List<InvoiceLine> _lines = [];
    public IReadOnlyList<InvoiceLine> Lines => _lines;

    // Faturaya giren okumalar (Meters modülündeki Id'ler).
    private readonly List<InvoiceReading> _readings = [];
    public IReadOnlyList<InvoiceReading> Readings => _readings;

    private Invoice() { }

    public static Invoice Create(
        InvoiceSubject subject,
        DateTimeOffset periodStartAt,
        DateTimeOffset periodEndAt,
        decimal consumptionKwh,
        IReadOnlyCollection<Guid> readingIds,
        TariffRate tariff,
        IReadOnlyList<ExtraCharge> charges,
        DateOnly issueDate,
        int dueDays,
        Guid createdByUserId,
        DateTimeOffset now)
    {
        if (periodEndAt <= periodStartAt) throw new ArgumentException("Period end must be after its start.", nameof(periodEndAt));
        if (readingIds.Count == 0) throw new ArgumentException("An invoice needs at least one reading.", nameof(readingIds));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(dueDays);

        var calculated = InvoiceCalculator.Calculate(consumptionKwh, tariff, charges);

        var invoice = new Invoice
        {
            Id = Guid.CreateVersion7(),
            Status = InvoiceStatus.Calculated,
            SubscriptionId = subject.SubscriptionId,
            SubscriptionNumber = subject.SubscriptionNumber,
            SubscriberId = subject.SubscriberId,
            SubscriberName = subject.SubscriberName,
            SubscriberIsCorporate = subject.SubscriberIsCorporate,
            ConsumptionPointId = subject.ConsumptionPointId,
            UniqueCode = subject.UniqueCode,
            PeriodStartAt = periodStartAt,
            PeriodEndAt = periodEndAt,
            ConsumptionKwh = consumptionKwh,
            TariffRateId = tariff.Id,
            Subtotal = calculated.Subtotal,
            TaxTotal = calculated.TaxTotal,
            Total = calculated.Total,
            IssueDate = issueDate,
            DueDate = issueDate.AddDays(dueDays),
            CreatedAt = now,
            CreatedByUserId = createdByUserId
        };

        var order = 1;
        foreach (var line in calculated.Lines)
        {
            invoice._lines.Add(new InvoiceLine(invoice.Id, order++, line));
        }

        foreach (var readingId in readingIds.Distinct())
        {
            invoice._readings.Add(new InvoiceReading(invoice.Id, readingId));
        }

        return invoice;
    }

    public void Approve(Guid userId, DateTimeOffset now)
    {
        if (Status != InvoiceStatus.Calculated)
        {
            throw new InvalidOperationException($"Only a calculated invoice can be approved (status: {Status}).");
        }

        Status = InvoiceStatus.Approved;
        ApprovedAt = now;
        ApprovedByUserId = userId;
        IntegrationStatus = InvoiceIntegrationStatus.Pending;
    }

    // Outbox işçisi GİB sonucunu işler (aynı DbContext, aynı transaction).
    public void MarkSentToGib(string reference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        IntegrationStatus = InvoiceIntegrationStatus.Sent;
        GibReference = reference;
    }

    public void MarkGibFailed() => IntegrationStatus = InvoiceIntegrationStatus.Failed;

    // Manuel müdahale sonrası tekrar kuyruğa.
    public void MarkGibPendingAgain()
    {
        if (IntegrationStatus == InvoiceIntegrationStatus.Failed) IntegrationStatus = InvoiceIntegrationStatus.Pending;
    }

    // Tahsilat (kısmi olabilir). Fazla ödeme kabul edilmez: tutar en fazla kalan borç.
    public Payment RecordPayment(decimal amount, PaymentChannel channel, string reference, DateTimeOffset paidAt, Guid? userId, DateTimeOffset now)
    {
        if (Status != InvoiceStatus.Approved)
        {
            throw new InvalidOperationException($"Only an approved invoice can be paid (status: {Status}).");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(amount, Remaining, nameof(amount));

        var payment = Payment.Create(Id, amount, channel, reference, paidAt, userId, now);
        _payments.Add(payment);

        PaidAmount += amount;
        PaymentStatus = PaidAmount >= Total ? PaymentStatus.Paid : PaymentStatus.PartiallyPaid;
        LastPaymentAt = paidAt;

        return payment;
    }

    public void MarkDisconnectionWarningSent(DateTimeOffset now) => DisconnectionWarningSentAt ??= now;

    // Dönüş: iptalden önce onaylı mıydı (okumaların "faturaya aktarıldı" işareti geri alınmalı mı).
    public bool Cancel(string reason, DateTimeOffset now)
    {
        if (Status == InvoiceStatus.Cancelled)
        {
            throw new InvalidOperationException("The invoice is already cancelled.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        reason = reason.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(reason.Length, CancellationReasonMaxLength, nameof(reason));

        var wasApproved = Status == InvoiceStatus.Approved;

        // Ödeme alınmış fatura iptal edilemez (önce iade / mahsup gerekir; o akış yok).
        if (PaidAmount > 0)
        {
            throw new InvalidOperationException("A paid invoice cannot be cancelled.");
        }

        Status = InvoiceStatus.Cancelled;
        CancelledAt = now;
        CancellationReason = reason;

        return wasApproved;
    }
}

// Faturanın kime/nereye kesildiği (Subscriptions'tan alınan, o anki bilgi).
public sealed record InvoiceSubject(
    Guid SubscriptionId, long SubscriptionNumber, Guid SubscriberId, string SubscriberName,
    Guid ConsumptionPointId, string UniqueCode, bool SubscriberIsCorporate = false);

// Fatura kalemi (FAT-REQ-02: kalemler ayrı satırlarda).
public sealed class InvoiceLine
{
    public Guid Id { get; private set; }
    public Guid InvoiceId { get; private set; }
    public int Order { get; private set; }
    public InvoiceLineType Type { get; private set; }
    public string Description { get; private set; } = "";
    public decimal Quantity { get; private set; }      // kWh ya da vergi matrahı (TL)
    public decimal UnitPrice { get; private set; }     // TL/kWh ya da oran
    public decimal Amount { get; private set; }

    private InvoiceLine() { }

    internal InvoiceLine(Guid invoiceId, int order, CalculatedLine line)
    {
        Id = Guid.CreateVersion7();
        InvoiceId = invoiceId;
        Order = order;
        Type = line.Type;
        Description = line.Description;
        Quantity = line.Quantity;
        UnitPrice = line.UnitPrice;
        Amount = line.Amount;
    }
}

// Faturaya giren okuma.
public sealed class InvoiceReading
{
    public Guid InvoiceId { get; private set; }
    public Guid ReadingId { get; private set; }

    private InvoiceReading() { }

    internal InvoiceReading(Guid invoiceId, Guid readingId)
    {
        InvoiceId = invoiceId;
        ReadingId = readingId;
    }
}
