using Kcetas.Meters.Domain;

namespace Kcetas.Meters.Features;

// API'den dışarı çıkan sayaç.
public sealed record MeterResponse(
    Guid Id,
    string SerialNumber,
    string? Brand,
    string? Model,
    int ManufactureYear,
    MeterPhase Phase,
    decimal Multiplier,
    MeterStatus Status,
    Guid? ConsumptionPointId,
    DateTimeOffset? InstalledAt,
    string? SealNumber,
    DateTimeOffset CreatedAt,
    Guid CreatedByUserId)
{
    public static MeterResponse From(Meter m) => new(
        m.Id, m.SerialNumber, m.Brand, m.Model, m.ManufactureYear,
        m.Phase, m.Multiplier, m.Status, m.ConsumptionPointId, m.InstalledAt, m.SealNumber, m.CreatedAt, m.CreatedByUserId);
}
