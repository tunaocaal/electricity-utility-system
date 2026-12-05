using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Features;

// API'den dışarı çıkan tüketim noktası.
public sealed record ConsumptionPointResponse(
    Guid Id,
    int DistrictId,
    string Neighborhood,
    string? BuildingNo,
    string? UnitNo,
    string AddressLine,
    decimal ConnectionPowerKw,
    ConsumerGroup ConsumerGroup,
    DateTimeOffset CreatedAt,
    Guid CreatedByUserId)
{
    public static ConsumptionPointResponse From(ConsumptionPoint p) => new(
        p.Id, p.DistrictId, p.Neighborhood, p.BuildingNo, p.UnitNo, p.AddressLine,
        p.ConnectionPowerKw, p.ConsumerGroup, p.CreatedAt, p.CreatedByUserId);
}
