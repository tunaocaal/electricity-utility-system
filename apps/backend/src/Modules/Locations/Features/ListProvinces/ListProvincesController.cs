using Kcetas.Locations.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Locations.Features.ListProvinces;

// GET /provinces -> the 81 provinces, sorted by plate code.
[ApiController]
[Route("provinces")]
public class ListProvincesController(LocationsDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProvinceResponse>>(200)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var provinces = await db.Provinces
            .OrderBy(x => x.Id)
            // Map to the response instead of the entity; the SQL selects only these columns too.
            .Select(x => new ProvinceResponse(x.Id, x.Name))
            .ToListAsync(ct);

        return Ok(provinces);
    }
}
