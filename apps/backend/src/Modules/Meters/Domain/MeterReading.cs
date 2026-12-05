namespace Kcetas.Meters.Domain;

// The index read from a meter: the total energy (kWh) it has counted since it was first installed.
// Consumption is not in one reading but in the difference between TWO readings: (new - previous) *
// meter multiplier. The previous index and the consumption are calculated and stored when the reading
// is taken (they never change later; the invoice relies on them). Single-rate (T) for now;
// day/peak/night (T1/T2/T3) later.
public sealed class MeterReading
{
    public const decimal MaxValue = 99_999_999m;
    public const int NoteMaxLength = 500;

    // The field device's clock may be a few minutes ahead; anything beyond that counts as "in the future".
    public static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(5);

    public Guid Id { get; private set; }
    public Guid MeterId { get; private set; }

    // The consumption point the meter was installed at when it was read: even if the meter
    // is later installed elsewhere, it stays clear where this reading belongs (who is
    // billed for it).
    public Guid ConsumptionPointId { get; private set; }

    public ReadingType Type { get; private set; }
    public ReadingSource Source { get; private set; }
    public ReadingStatus Status { get; private set; }

    // The read index. null when unreadable, with UnreadableReason set.
    public decimal? Value { get; private set; }
    public UnreadableReason? UnreadableReason { get; private set; }

    // The index of the previous valid reading it was compared to and the consumption in
    // between (kWh, multiplier included). null for the first reading / an unreadable reading.
    public decimal? PreviousValue { get; private set; }
    public decimal? Consumption { get; private set; }

    public bool IsAnomaly { get; private set; }
    public string? AnomalyReason { get; private set; }

    // Field note (explanation of why it was unreadable etc.).
    public string? Note { get; private set; }

    // When it was read at the meter (not when it was saved: field staff can read where there is no internet and send later).
    public DateTimeOffset ReadAt { get; private set; }

    public Guid ReadByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    // The work order this reading is the result of, if any (WorkOrders module; no FK). Also
    // used as an idempotency key so the same work order result is not applied twice.
    public Guid? WorkOrderId { get; private set; }

    // The Id the field device gave the reading (offline queue, SAH-REQ-05): one record even if the same reading is sent twice.
    public Guid? ClientId { get; private set; }

    public void SetClientId(Guid clientId)
    {
        if (ClientId is not null) throw new InvalidOperationException("Client id is already set.");
        ClientId = clientId;
    }

    // The invoice it was billed on, if any (Billing module; no FK).
    public Guid? BilledInvoiceId { get; private set; }

    public Guid? ReviewedByUserId { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    private MeterReading() { }

    // Can it be the base for an invoice / the next reading?
    public bool IsValidBase => Value is not null && Status is ReadingStatus.Approved or ReadingStatus.Billed;

    // The read index.
    //   previous: this meter's latest VALID reading (IsValidBase), or null.
    //   hasReadingSinceInstall: whether there is a valid reading since the meter was installed at this point (initial reading rule).
    //   typicalDailyConsumption: the daily average of recent periods (anomaly check), or null.
    public static MeterReading Record(
        Meter meter,
        ReadingType type,
        ReadingSource source,
        decimal value,
        MeterReading? previous,
        bool hasReadingSinceInstall,
        decimal? typicalDailyConsumption,
        string? note,
        DateTimeOffset readAt,
        Guid readByUserId,
        DateTimeOffset now,
        Guid? workOrderId = null,
        decimal highConsumptionFactor = ReadingRules.DefaultHighConsumptionFactor)
    {
        var reading = New(meter, type, source, note, readAt, readByUserId, now);
        reading.WorkOrderId = workOrderId;

        ArgumentOutOfRangeException.ThrowIfNegative(value);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaxValue);

        // An initial reading can only be the first valid reading after installation.
        if (type == ReadingType.Initial && hasReadingSinceInstall)
        {
            throw new InvalidOperationException("An initial reading is only allowed before any other reading at this installation.");
        }

        if (previous is not null)
        {
            if (previous.MeterId != meter.Id || !previous.IsValidBase)
            {
                throw new ArgumentException("Previous reading must be a valid reading of the same meter.", nameof(previous));
            }

            if (readAt <= previous.ReadAt)
            {
                throw new ArgumentOutOfRangeException(nameof(readAt), "A reading must be after the previous one.");
            }

            // A meter does not count backwards: a lower value means either a wrong reading or a replaced meter.
            if (value < previous.Value)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "A reading cannot be lower than the previous one.");
            }

            // Consumption only between two readings of the SAME installation: if the previous reading was
            // taken before the meter was installed at this point (the meter was somewhere else before), the
            // difference is another address's consumption. So the first reading after installation (initial
            // index / new meter on replacement) has no consumption.
            if (previous.ReadAt >= meter.InstalledAt)
            {
                reading.PreviousValue = previous.Value;
                reading.Consumption = (value - previous.Value!.Value) * meter.Multiplier;
            }
        }

        reading.Value = value;
        (reading.IsAnomaly, reading.AnomalyReason) = ReadingRules.CheckAnomaly(
            type, reading.Consumption, previous?.ReadAt, readAt, typicalDailyConsumption, highConsumptionFactor);

        // Requirement 10.1: with an anomaly it waits for review; otherwise it is approved directly.
        reading.Status = reading.IsAnomaly ? ReadingStatus.PendingReview : ReadingStatus.Approved;

        return reading;
    }

    // The meter could not be read: the reason is recorded, there is no index. Not part of consumption, no approval needed.
    public static MeterReading RecordUnreadable(
        Meter meter,
        ReadingSource source,
        UnreadableReason reason,
        string? note,
        DateTimeOffset readAt,
        Guid readByUserId,
        DateTimeOffset now)
    {
        if (!Enum.IsDefined(reason))
        {
            throw new ArgumentOutOfRangeException(nameof(reason));
        }

        if (reason == Domain.UnreadableReason.Other && string.IsNullOrWhiteSpace(note))
        {
            throw new ArgumentException("A note is required when the reason is Other.", nameof(note));
        }

        var reading = New(meter, ReadingType.Periodic, source, note, readAt, readByUserId, now);
        reading.UnreadableReason = reason;
        reading.Status = ReadingStatus.Approved;
        return reading;
    }

    // Someone approves an anomalous reading ("yes, it really consumed this much").
    public void Approve(Guid reviewerUserId, DateTimeOffset now)
    {
        EnsurePending();
        Status = ReadingStatus.Approved;
        ReviewedByUserId = reviewerUserId;
        ReviewedAt = now;
    }

    // Wrong reading: not used in any calculation; the meter is read again.
    public void Reject(Guid reviewerUserId, string reason, DateTimeOffset now)
    {
        EnsurePending();
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Status = ReadingStatus.Rejected;
        RejectionReason = reason.Trim();
        ReviewedByUserId = reviewerUserId;
        ReviewedAt = now;
    }

    // Billed. Calling it again for the same invoice does nothing (idempotent).
    public void MarkBilled(Guid invoiceId)
    {
        if (Status == ReadingStatus.Billed && BilledInvoiceId == invoiceId) return;

        if (Status != ReadingStatus.Approved)
        {
            throw new InvalidOperationException($"Only an approved reading can be billed (status: {Status}).");
        }

        Status = ReadingStatus.Billed;
        BilledInvoiceId = invoiceId;
    }

    // The invoice was cancelled: the reading can be billed again.
    public void UnmarkBilled(Guid invoiceId)
    {
        if (Status != ReadingStatus.Billed || BilledInvoiceId != invoiceId) return;

        Status = ReadingStatus.Approved;
        BilledInvoiceId = null;
    }

    private void EnsurePending()
    {
        if (Status != ReadingStatus.PendingReview)
        {
            throw new InvalidOperationException($"Only a reading pending review can be approved or rejected (status: {Status}).");
        }
    }

    // The part shared by both kinds.
    private static MeterReading New(
        Meter meter, ReadingType type, ReadingSource source, string? note,
        DateTimeOffset readAt, Guid readByUserId, DateTimeOffset now)
    {
        if (meter.Status != MeterStatus.Installed || meter.ConsumptionPointId is not { } pointId)
        {
            throw new InvalidOperationException("Only an installed meter can be read.");
        }

        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (!Enum.IsDefined(source)) throw new ArgumentOutOfRangeException(nameof(source));

        if (readAt > now + ClockTolerance)
        {
            throw new ArgumentOutOfRangeException(nameof(readAt), "A reading cannot be in the future.");
        }

        // A reading cannot be taken before the meter was installed at this point.
        if (readAt < meter.InstalledAt)
        {
            throw new ArgumentOutOfRangeException(nameof(readAt), "A reading cannot be before the meter was installed.");
        }

        if (readByUserId == Guid.Empty)
        {
            throw new ArgumentException("Reader is required.", nameof(readByUserId));
        }

        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note is { Length: > NoteMaxLength }) throw new ArgumentOutOfRangeException(nameof(note));

        return new MeterReading
        {
            Id = Guid.CreateVersion7(),
            MeterId = meter.Id,
            ConsumptionPointId = pointId,
            Type = type,
            Source = source,
            Note = note,
            ReadAt = readAt,
            ReadByUserId = readByUserId,
            CreatedAt = now
        };
    }
}
