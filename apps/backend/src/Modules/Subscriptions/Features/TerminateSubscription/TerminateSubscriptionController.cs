using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.WorkOrders.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.TerminateSubscription;

public sealed record TerminateSubscriptionRequest([Required] DateOnly? EndDate);

// POST /subscriptions/{id}/terminate -> sözleşmeyi bitir (henüz aktif olmayanı da: vazgeçildi).
// Zaten bitmişse 409; bitiş başlangıçtan önceyse 400.
// "Durum değiştiren bir eylem" olduğu için PUT/PATCH değil, adı konmuş bir POST.
[ApiController]
[Route("subscriptions/{id:guid}/terminate")]
[Authorize]
public class TerminateSubscriptionController(SubscriptionsDbContext db, IWorkOrderRequests workOrders, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Terminate(Guid id, TerminateSubscriptionRequest request, CancellationToken ct)
    {
        var subscription = await db.Subscriptions.FirstOrDefaultAsync(x => x.Id == id, ct);

        if (subscription is null)
        {
            return NotFound();
        }

        if (subscription.Status == SubscriptionStatus.Terminated)
        {
            return Conflict("The subscription is already terminated.");
        }

        if (request.EndDate!.Value < subscription.StartDate)
        {
            ModelState.AddModelError(nameof(request.EndDate), "End date cannot be before the start date.");
            return ValidationProblem(ModelState);
        }

        var wasInUse = subscription.Terminate(request.EndDate.Value, clock.GetUtcNow());

        // Kullanımdaki (aktif/askıda) sözleşme bittiyse nokta "pasif"e düşer. Aynı DbContext:
        // sözleşme + nokta TEK SaveChanges'te, yani tek transaction'da yazılır.
        // (ABN-06 son okuma iş emri + kapanış faturası, o modüller gelince buraya bağlanacak.)
        if (wasInUse)
        {
            var point = await db.ConsumptionPoints.FirstAsync(x => x.Id == subscription.ConsumptionPointId, ct);
            point.Deactivate();
        }

        await db.SaveChangesAsync(ct);

        // ABN-06: kullanımdaki sözleşme bittiyse son okuma iş emri açılır (tamamlanınca kapanış faturası kesilir).
        // Fesih kaydedildikten SONRA, ayrı modülde: iş emri açılamazsa fesih geri alınmaz, cevapta belirtilir.
        Guid? finalReadingWorkOrderId = null;
        if (wasInUse && User.GetUserId() is { } userId)
        {
            finalReadingWorkOrderId = await workOrders.RequestFinalReadingAsync(subscription.ConsumptionPointId, subscription.Id, userId, ct);
        }

        var response = await db.SubscriptionResponses().FirstAsync(x => x.Id == id, ct);
        return Ok(new { Subscription = response, FinalReadingWorkOrderId = finalReadingWorkOrderId });
    }
}
