using Kcetas.Subscriptions.Contracts;
using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Features;

// The consumption point as it leaves the API.
public sealed record ConsumptionPointResponse(
    Guid Id,
    string UniqueCode,
    ConsumptionPointStatus Status,
    DateTimeOffset? ConnectionApprovedAt,
    int DistrictId,
    string Neighborhood,
    string? BuildingNo,
    string? UnitNo,
    string AddressLine,
    decimal? Latitude,
    decimal? Longitude,
    decimal ConnectionPowerKw,
    ConsumerGroup ConsumerGroup,
    DateTimeOffset CreatedAt,
    Guid CreatedByUserId)
{
    public static ConsumptionPointResponse From(ConsumptionPoint p) => new(
        p.Id, p.UniqueCode, p.Status, p.ConnectionApprovedAt, p.DistrictId, p.Neighborhood, p.BuildingNo, p.UnitNo, p.AddressLine,
        p.Latitude, p.Longitude, p.ConnectionPowerKw, p.ConsumerGroup, p.CreatedAt, p.CreatedByUserId);
}
