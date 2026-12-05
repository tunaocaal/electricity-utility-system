using Kcetas.Auth.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.CreateSubscriber;

// POST /subscribers -> yeni abone (bireysel ya da kurumsal). Aynı TCKN/VKN varsa 409.
[ApiController]
[Route("subscribers")]
[Authorize]
public class CreateSubscriberController(SubscriptionsDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateSubscriberRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var now = clock.GetUtcNow();
        Subscriber subscriber;

        if (request.Type == SubscriberType.Individual)
        {
            var nationalId = request.NationalId!.Trim();

            if (await db.Subscribers.AnyAsync(x => x.NationalId == nationalId, ct))
            {
                return Conflict("A subscriber with this national id already exists.");
            }

            subscriber = Subscriber.CreateIndividual(
                request.FirstName!, request.LastName!, nationalId, request.ToContact(), userId, now);
        }
        else
        {
            var taxNumber = request.TaxNumber!.Trim();

            if (await db.Subscribers.AnyAsync(x => x.TaxNumber == taxNumber, ct))
            {
                return Conflict("A subscriber with this tax number already exists.");
            }

            subscriber = Subscriber.CreateCorporate(
                request.CompanyName!, taxNumber, request.ToContact(), userId, now);
        }

        db.Subscribers.Add(subscriber);
        await db.SaveChangesAsync(ct);

        return Created($"/subscribers/{subscriber.Id}", SubscriberResponse.From(subscriber, User.CanViewPersonalData()));
    }
}
