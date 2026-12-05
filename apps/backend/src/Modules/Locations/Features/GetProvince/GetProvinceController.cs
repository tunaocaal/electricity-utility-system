using Kcetas.Locations.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Locations.Features.GetProvince;

// GET /provinces/{id} -> a single province (id = plate code). 404 if not found.
[ApiController]
[Route("provinces")]
public class GetProvinceController(LocationsDbContext db) : ControllerBase
{
    // {id:int} -> if the value in the URL is not a number (/provinces/abc) this method never runs and 404 is returned.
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
