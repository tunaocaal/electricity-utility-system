namespace Kcetas.Billing.Domain;

// Submission status to GİB (e-Invoice / e-Archive). An invoice is queued when it is approved
// (requirement 6.2).
public enum InvoiceIntegrationStatus
{
    NotQueued,  // not approved, nothing to send
    Pending,    // waiting in the outbox / will be retried ("in integration")
    Sent,       // accepted by GİB ("sent"): can no longer be changed directly
    Failed      // attempts exhausted / permanent error: manual intervention ("failed")
}

public enum PaymentStatus
{
    Unpaid,
    PartiallyPaid,
    Paid
}

public enum InvoiceStatus
{
    Calculated,  // calculated, waiting for approval (not a valid debt yet)
    Approved,    // approved: the debt exists, readings are "billed"
    Cancelled    // cancelled (wrong reading / objection)
}

// Invoice: the charge for a contract's consumption in one period. The period is defined by readings:
// the consumption of approved readings in (PeriodStartAt, PeriodEndAt].
public sealed class Invoice
{
    public const int CancellationReasonMaxLength = 500;

    public Guid Id { get; private set; }

    // "KC2026" + a 7-digit sequence (KC20260000001). From a sequence; filled on save (requirement 6.1.1).
    public string Number { get; private set; } = null!;

    public InvoiceStatus Status { get; private set; }

    // Records of other modules (no FK, Id + the value at that moment).
    public Guid SubscriptionId { get; private set; }
    public long SubscriptionNumber { get; private set; }
    public Guid SubscriberId { get; private set; }
    public string SubscriberName { get; private set; } = "";
    public bool SubscriberIsCorporate { get; private set; }
    public Guid ConsumptionPointId { get; private set; }
    public string UniqueCode { get; private set; } = "";

    // Period: from the moment of the start reading (exclusive) to the moment of the last reading (inclusive).
    public DateTimeOffset PeriodStartAt { get; private set; }
    public DateTimeOffset PeriodEndAt { get; private set; }

    public decimal ConsumptionKwh { get; private set; }

    // The tariff used (even if prices change, this invoice stays linked to this row).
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

    // The document reference returned by GİB (like an ETTN); set once sent.
    public string? GibReference { get; private set; }

    // Collections.
    public decimal PaidAmount { get; private set; }
    public PaymentStatus PaymentStatus { get; private set; }
    public DateTimeOffset? LastPaymentAt { get; private set; }

    // When the disconnection warning was sent after the due date (5.3: the waiting period starts here).
    public DateTimeOffset? DisconnectionWarningSentAt { get; private set; }

    public decimal Remaining => Total - PaidAmount;

    // Approved, not fully paid and past the due date.
    public bool IsOverdue(DateOnly today) => Status == InvoiceStatus.Approved && PaymentStatus != PaymentStatus.Paid && DueDate < today;

    private readonly List<Payment> _payments = [];
    public IReadOnlyList<Payment> Payments => _payments;

    private readonly List<InvoiceLine> _lines = [];
    public IReadOnlyList<InvoiceLine> Lines => _lines;

    // Readings included in the invoice (Ids in the Meters module).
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

    // The outbox worker processes the GİB result (same DbContext, same transaction).
    public void MarkSentToGib(string reference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        IntegrationStatus = InvoiceIntegrationStatus.Sent;
        GibReference = reference;
    }

    public void MarkGibFailed() => IntegrationStatus = InvoiceIntegrationStatus.Failed;

    // Back to the queue after manual intervention.
    public void MarkGibPendingAgain()
    {
        if (IntegrationStatus == InvoiceIntegrationStatus.Failed) IntegrationStatus = InvoiceIntegrationStatus.Pending;
    }

    // A payment (can be partial). Overpayment is not accepted: the amount is at most the remaining debt.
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

    // Returns: was it approved before cancellation (should the readings' "billed" mark be undone).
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

        // An invoice with payments cannot be cancelled (it needs a refund / offset first; that flow does not exist).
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

// Who/where the invoice is issued to (taken from Subscriptions, as of that moment).
public sealed record InvoiceSubject(
    Guid SubscriptionId, long SubscriptionNumber, Guid SubscriberId, string SubscriberName,
    Guid ConsumptionPointId, string UniqueCode, bool SubscriberIsCorporate = false);

// Invoice line (FAT-REQ-02: items on separate lines).
public sealed class InvoiceLine
{
    public Guid Id { get; private set; }
    public Guid InvoiceId { get; private set; }
    public int Order { get; private set; }
    public InvoiceLineType Type { get; private set; }
    public string Description { get; private set; } = "";
    public decimal Quantity { get; private set; }      // kWh or tax base (TRY)
    public decimal UnitPrice { get; private set; }     // TRY/kWh or rate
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

// A reading included in the invoice.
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
