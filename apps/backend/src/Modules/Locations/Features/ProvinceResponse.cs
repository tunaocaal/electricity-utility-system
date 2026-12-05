namespace Kcetas.Locations.Features;

// The province as it leaves the API. We return this, not the entity (Province): a
// field added to Province later for internal use does not leak into the API by
// itself. It sits at the root of Features because both the list and the
// single-province endpoints use it.
public sealed record ProvinceResponse(int Id, string Name);
