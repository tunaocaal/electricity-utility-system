namespace Kcetas.Billing.Domain;

// Target system (requirement 6.2.1).
public enum IntegrationTarget
{
    GibEInvoice,   // GİB e-Invoice (corporate recipient)
    GibEArchive,   // GİB e-Archive (individual recipient)
    Erp            // muhasebe / ERP
}

public enum OutboxMessageKind
{
    InvoiceIssued,     // invoice approved: send
    InvoiceCancelled   // a sent invoice was cancelled: send a cancellation notice
}

public enum OutboxStatus
{
    Pending,             // to be sent (first attempt or retry)
    Sent,                // accepted by the other side
    ManualIntervention,  // permanent error or no attempts left: a person must look at it
    Skipped              // no longer needed before it was sent (e.g. the invoice was cancelled before sending)
}

// Outbox row: a request to "send this invoice to that system". Written in the SAME transaction as the
// invoice approval: an approved invoice cannot lose its send request, and a send request cannot exist
// for an unapproved invoice. The background worker (OutboxDispatcher) sends it and retries with a
// growing delay on failure.
public sealed class OutboxMessage
{
    public const int DefaultMaxAttempts = 5;   // requirement ENT-03: the actual value is in the parameter table (integration.outbox_max_attempts)
    public static readonly TimeSpan FirstRetryDelay = TimeSpan.FromSeconds(10);

    public Guid Id { get; private set; }
    public Guid InvoiceId { get; private set; }
    public IntegrationTarget Target { get; private set; }
    public OutboxMessageKind Kind { get; private set; }

    // ENT-01: one row per invoice + target + event (unique). Also sent to the other side; a second request
    // with the same key counts as a duplicate there too.
    public string IdempotencyKey { get; private set; } = "";

    // ENT-02: every send is logged with this; the same Id appears in the other side's logs.
    public Guid CorrelationId { get; private set; }

    // The document to send (JSON). ENT-04: contains NO personal data such as identity numbers.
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

    // transient: temporary error (timeout, service down) -> retry. Permanent errors (schema error, no
    // recipient) are not fixed by retrying -> straight to manual intervention.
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

        // Exponential backoff: 10 s, 20 s, 40 s, 80 s... Do not pile on when the other side is struggling.
        NextAttemptAt = now + FirstRetryDelay * Math.Pow(2, AttemptCount - 1);
    }

    // Someone fixed the problem (e.g. corrected the recipient): start over.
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

    // No longer needed before it was sent.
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
