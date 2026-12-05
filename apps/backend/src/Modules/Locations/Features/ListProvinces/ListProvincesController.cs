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
    [ProducesResponseType<IReadOnlyList<ProvinceResponse>>(200)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var provinces = await db.Provinces
            .OrderBy(x => x.Id)
            // Entity yerine response'a çevir; SQL de sadece bu kolonları seçer.
            .Select(x => new ProvinceResponse(x.Id, x.Name))
            .ToListAsync(ct);

        return Ok(provinces);
    }
}
