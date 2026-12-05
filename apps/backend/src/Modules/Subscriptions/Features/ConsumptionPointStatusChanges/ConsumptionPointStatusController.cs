using Kcetas.Billing.Contracts;
using Kcetas.Subscriptions.Domain;
using Kcetas.WorkOrders.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Features.ConsumptionPointStatusChanges;

// Tüketim noktasının elle değiştirilen durumları:
//   POST /consumption-points/{id}/approve-connection  -> PendingConnection -> Connectable
//   POST /consumption-points/{id}/close               -> kapat (aktif sözleşme varsa olmaz)
// Active / Passive geçişleri sözleşme akışından otomatik gelir, burada yok.
[ApiController]
[Route("consumption-points/{id:guid}")]
[Authorize]
public class ConsumptionPointStatusController(SubscriptionsDbContext db, IOpenWorkOrders workOrders, IDebts debts, TimeProvider clock) : ControllerBase
{
    [HttpPost("approve-connection")]
    public Task<IActionResult> ApproveConnection(Guid id, CancellationToken ct) =>
        Change(id, ConsumptionPointStatus.PendingConnection, p => p.ApproveConnection(clock.GetUtcNow()), ct);

    [HttpPost("close")]
    public async Task<IActionResult> Close(Guid id, CancellationToken ct)
    {
        // Gereksinim 4.1.3: kapatırken açık sözleşme kontrol edilir. (Açık iş emri ve ödenmemiş
        // kapanış faturası kontrolleri o modüller gelince eklenecek.)
        if (await db.Subscriptions.AnyAsync(x => x.ConsumptionPointId == id && x.Status != SubscriptionStatus.Terminated, ct))
        {
            return Conflict("The consumption point has an open subscription. Terminate it first.");
        }

        // 4.1.3: açık iş emri ve ödenmemiş (kapanış) fatura da kontrol edilir (WorkOrders ve Billing'e soru).
        if (await workOrders.AnyOpenAtAsync(id, ct))
        {
            return Conflict("The consumption point has an open work order.");
        }

        if (await debts.HasUnpaidAtPointAsync(id, ct))
        {
            return Conflict("The consumption point has an unpaid invoice.");
        }

        return await Change(id, null, p => p.Close(), ct);
    }

    private async Task<IActionResult> Change(Guid id, ConsumptionPointStatus? expected, Action<ConsumptionPoint> change, CancellationToken ct)
    {
        var point = await db.ConsumptionPoints.FirstOrDefaultAsync(x => x.Id == id, ct);

        if (point is null)
        {
            return NotFound();
        }

        try
        {
            change(point);
        }
        // Durum makinesi geçişe izin vermedi (örn. kapalı noktayı onaylamak): 409.
        catch (InvalidOperationException e)
        {
            return Conflict(e.Message);
        }

        await db.SaveChangesAsync(ct);

        return Ok(ConsumptionPointResponse.From(point));
    }
}
