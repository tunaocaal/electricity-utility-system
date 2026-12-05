namespace Kcetas.Locations.Contracts;

// The question the Locations module answers for other modules: "does this district
// exist, and what is it?" Other modules never query the locations schema; they ask
// Locations through this interface. The implementation is in Locations
// (Integration/Districts.cs), registered in LocationsModule.
public interface IDistricts
{
    // null if there is no such district.
    Task<DistrictInfo?> FindAsync(int districtId, CancellationToken ct);
}

// What is exposed: not the entity (District), only what is needed.
public sealed record DistrictInfo(int Id, int ProvinceId, string Name);
