using Kcetas.Meters.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Meters.Features.GetMeter;

// GET /meters/{id} -> a single meter; 404 if not found.
[ApiController]
[Route("meters")]
[Authorize]
public class GetMeterController(MetersDbContext db) : ControllerBase
{
    // {id:guid}: if it is not a Guid this method does not run (404).
    [HttpGet("{id:guid}")]
    [ProducesResponseType<MeterResponse>(200)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var meter = await db.Meters.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

        return meter is null ? NotFound() : Ok(MeterResponse.From(meter));
    }
}
