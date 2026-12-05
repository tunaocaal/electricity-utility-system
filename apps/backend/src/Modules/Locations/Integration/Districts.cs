using Kcetas.Locations.Contracts;
using Kcetas.Locations.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Locations.Integration;

// Implementation of IDistricts. "internal": invisible outside Locations; other
// modules only know the interface (Contracts), DI provides this class.
internal sealed class Districts(LocationsDbContext db) : IDistricts
{
    public Task<DistrictInfo?> FindAsync(int districtId, CancellationToken ct)
    {
        return db.Districts
            .Where(x => x.Id == districtId)
            .Select(x => new DistrictInfo(x.Id, x.ProvinceId, x.Name))
            .FirstOrDefaultAsync(ct);
    }
}
