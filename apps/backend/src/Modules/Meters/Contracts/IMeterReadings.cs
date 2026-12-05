namespace Kcetas.Meters.Contracts;

// Questions other modules ask about readings, and commands from billing.
public interface IMeterReadings
{
    // The latest valid (approved, with a value) reading of the meter CURRENTLY installed at the point; null if none.
    Task<ValidReading?> FindLatestValidAtAsync(Guid consumptionPointId, CancellationToken ct);

    // A single reading (by Id); null if none.
    Task<ValidReading?> FindAsync(Guid readingId, CancellationToken ct);

    // All readings at the point taken AFTER "after" (any status), oldest first. Billing
    // builds the period from this: it sums the consumption of approved ones and stops if one
    // is pending.
    Task<IReadOnlyList<PeriodReading>> ListAtPointAfterAsync(Guid consumptionPointId, DateTimeOffset after, CancellationToken ct);

    // The invoice was approved: these readings become "billed". Can be called again for the same invoice (idempotent).
    Task MarkBilledAsync(Guid invoiceId, IReadOnlyCollection<Guid> readingIds, CancellationToken ct);

    // The invoice was cancelled: its readings can be billed again.
    Task UnmarkBilledAsync(Guid invoiceId, CancellationToken ct);
}

public sealed record ValidReading(Guid ReadingId, Guid MeterId, decimal Value, DateTimeOffset ReadAt);

// Status: "PendingReview" / "Approved" / "Rejected" / "Billed" (the name of Meters' internal enum).
public sealed record PeriodReading(
    Guid ReadingId, Guid MeterId, string Type, string Status, decimal? Value, decimal? Consumption, DateTimeOffset ReadAt);
