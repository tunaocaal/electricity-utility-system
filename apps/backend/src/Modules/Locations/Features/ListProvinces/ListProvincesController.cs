using Kcetas.Locations.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Locations.Features.ListProvinces;

// GET /provinces -> 81 ilin listesi, plaka koduna göre sıralı.
[ApiController]
[Route("provinces")]
public class ListProvincesController(LocationsDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var provinces = await db.Provinces
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync(ct);

        return Ok(provinces);
    }
}
