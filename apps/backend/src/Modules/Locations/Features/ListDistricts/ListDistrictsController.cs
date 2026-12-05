using Kcetas.Locations.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Locations.Features.ListDistricts;

// GET /provinces/{provinceId}/districts -> the districts of a province, sorted
// by name. 404 if the province does not exist; an empty list ([]) if it exists
// but has no districts loaded.
[ApiController]
[Route("provinces/{provinceId:int}/districts")]
public class ListDistrictsController(LocationsDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DistrictResponse>>(200)]
    public async Task<IActionResult> List(int provinceId, CancellationToken ct)
    {
        var provinceExists = await db.Provinces.AnyAsync(x => x.Id == provinceId, ct);

        if (!provinceExists)
        {
            return NotFound();
        }

        var districts = await db.Districts
            .Where(x => x.ProvinceId == provinceId)
            .OrderBy(x => x.Name)
            .Select(x => new DistrictResponse(x.Id, x.ProvinceId, x.Name))
            .ToListAsync(ct);

        return Ok(districts);
    }
}
