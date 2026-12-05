using Kcetas.Meters.Domain;

namespace Kcetas.Meters.Features.Readings;

// The reading as it leaves the API.
public sealed record MeterReadingResponse(
    Guid Id,
    Guid MeterId,
    Guid ConsumptionPointId,
    ReadingType Type,
    ReadingSource Source,
    ReadingStatus Status,
    decimal? Value,
    UnreadableReason? UnreadableReason,
    decimal? PreviousValue,
    // Consumption since the previous valid reading (kWh, multiplier included). null for the first / an unreadable reading.
    decimal? Consumption,
    bool IsAnomaly,
    string? AnomalyReason,
    string? Note,
    DateTimeOffset ReadAt,
    Guid ReadByUserId,
    Guid? WorkOrderId,
    Guid? ReviewedByUserId,
    DateTimeOffset? ReviewedAt,
    string? RejectionReason)
{
    public static MeterReadingResponse From(MeterReading r) => new(
        r.Id, r.MeterId, r.ConsumptionPointId, r.Type, r.Source, r.Status, r.Value, r.UnreadableReason,
        r.PreviousValue, r.Consumption, r.IsAnomaly, r.AnomalyReason, r.Note, r.ReadAt, r.ReadByUserId, r.WorkOrderId,
        r.ReviewedByUserId, r.ReviewedAt, r.RejectionReason);
}
