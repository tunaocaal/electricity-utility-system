using Kcetas.Auth.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.CreateSubscriber;

// POST /subscribers -> a new subscriber (individual or corporate). 409 if the same national id / tax number exists.
[ApiController]
[Route("subscribers")]
[Authorize]
public class CreateSubscriberController(SubscriptionsDbContext db, DataMode dataMode, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<SubscriberResponse>(201)]
    public async Task<IActionResult> Create(CreateSubscriberRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        // GUV-REQ-03: no real personal data in the demo environment. The system cannot know whether a national
        // id is real, so it asks the person for an explicit confirmation and marks the record as "synthetic".
        if (dataMode.IsDemo && !request.SyntheticDataConfirmed)
        {
            ModelState.AddModelError(nameof(request.SyntheticDataConfirmed),
                "This is a demo environment: do not enter real personal data. Confirm that the data is synthetic (syntheticDataConfirmed: true).");
            return ValidationProblem(ModelState);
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

        if (dataMode.IsDemo)
        {
            subscriber.MarkSynthetic();
        }

        db.Subscribers.Add(subscriber);
        await db.SaveChangesAsync(ct);

        return Created($"/subscribers/{subscriber.Id}", SubscriberResponse.From(subscriber, User.CanViewPersonalData()));
    }
}
