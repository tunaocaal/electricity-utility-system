namespace Kcetas.Locations.Features;

// The district as it leaves the API (we return this, not the entity; see ProvinceResponse).
public sealed record DistrictResponse(int Id, int ProvinceId, string Name);
