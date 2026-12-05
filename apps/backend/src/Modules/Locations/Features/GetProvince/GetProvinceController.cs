using Kcetas.Locations.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Locations.Features.GetProvince;

// GET /provinces/{id} -> tek il (id = plaka kodu). Yoksa 404.
[ApiController]
[Route("provinces")]
public class GetProvinceController(LocationsDbContext db) : ControllerBase
{
    // {id:int} -> adresteki değer sayı değilse (/provinces/abc) bu metot hiç çalışmaz, 404 döner.
    [HttpGet("{id:int}")]
    [ProducesResponseType<ProvinceResponse>(200)]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var province = await db.Provinces
            .Where(x => x.Id == id)
            .Select(x => new ProvinceResponse(x.Id, x.Name))
            .FirstOrDefaultAsync(ct);

        if (province is null)
        {
            return NotFound();
        }

        return Ok(province);
    }
}
