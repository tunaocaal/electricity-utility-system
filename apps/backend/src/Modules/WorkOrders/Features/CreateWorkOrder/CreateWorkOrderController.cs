using System.Globalization;
using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Billing.Contracts;
using Kcetas.Meters.Contracts;
using Kcetas.Subscriptions.Contracts;
using Kcetas.WorkOrders.Domain;
using Kcetas.WorkOrders.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kcetas.WorkOrders.Features.CreateWorkOrder;

public sealed record CreateWorkOrderRequest(
    [Required] WorkOrderType? Type,
    [Required] Guid? ConsumptionPointId,
    WorkOrderPriority Priority = WorkOrderPriority.Normal,
    WorkOrderReason? Reason = null,
    [MaxLength(WorkOrder.DescriptionMaxLength)] string? Description = null,
    DateOnly? PlannedDate = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Type is { } type && !WorkOrder.NeedsReason(type) && Reason is not null)
            yield return new($"A {type} has no reason.", [nameof(Reason)]);

        if (Type is { } t && WorkOrder.NeedsReason(t) && Reason is null)
            yield return new("A reason is required for replacement and removal.", [nameof(Reason)]);

        if (Reason == WorkOrderReason.Other && string.IsNullOrWhiteSpace(Description))
            yield return new("A description is required when the reason is Other.", [nameof(Description)]);
    }
}

// POST /work-orders -> yeni iş emri ("açık"). Nokta yoksa 400; nokta kapalıysa, sayaç durumu tipe
// uymuyorsa (bağlamada sayaç zaten var / değişimde-sökmede yok) ya da aynı tipte açık iş emri varsa 409.
[ApiController]
[Route("work-orders")]
[Authorize]
public class CreateWorkOrderController(
    WorkOrdersDbContext db,
    IConsumptionPoints points,
    IMeterInstallations installations,
    IDebts debts,
    TimeProvider clock) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<WorkOrderResponse>(201)]
    public async Task<IActionResult> Create(CreateWorkOrderRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var pointId = request.ConsumptionPointId!.Value;
        var type = request.Type!.Value;

        // İki modüle soru: nokta (Subscriptions) ve noktadaki sayaç (Meters).
        var point = await points.FindAsync(pointId, ct);

        if (point is null)
        {
            ModelState.AddModelError(nameof(request.ConsumptionPointId), "Consumption point not found.");
            return ValidationProblem(ModelState);
        }

        if (point.IsClosed)
        {
            return Conflict("The consumption point is closed.");
        }

        var installed = await installations.FindInstalledAtAsync(pointId, ct);

        if (type == WorkOrderType.MeterInstallation && installed is not null)
        {
            return Conflict($"The consumption point already has a meter ({installed.SerialNumber}). Create a replacement instead.");
        }

        if (type is not WorkOrderType.MeterInstallation && installed is null)
        {
            return Conflict("The consumption point has no installed meter.");
        }

        if (type == WorkOrderType.FinalReading)
        {
            return Conflict("Final reading work orders are opened automatically when a subscription is terminated.");
        }

        // Kesme / açma (gereksinim 5.3): sözleşme ve borç kuralları (Billing'e soru).
        Guid? subscriptionId = null;
        var requiresApproval = false;

        if (type == WorkOrderType.Disconnection)
        {
            if (point.OpenSubscriptionStatus != "Active")
            {
                return Conflict("Only an active subscription can be disconnected.");
            }

            // SAH-07: korumalı abone.
            if (point.SubscriberProtection == "Blocked")
            {
                return Conflict("The subscriber is protected from disconnection.");
            }

            requiresApproval = point.SubscriberProtection == "ManualApproval";

            // SAH-01: açık borç + kesme uyarısı + bekleme süresi.
            var debt = await debts.GetAsync(point.OpenSubscriptionId!.Value, ct);
            if (!debt.CanDisconnect)
            {
                return Conflict($"Disconnection is not allowed: {debt.Reason}");
            }

            subscriptionId = point.OpenSubscriptionId;
        }

        if (type == WorkOrderType.Reconnection)
        {
            if (point.OpenSubscriptionStatus != "Suspended")
            {
                return Conflict("Only a suspended (disconnected) subscription can be reconnected.");
            }

            // SAH-04: ödeme gelmeden borçtan dolayı açma iş emri oluşturulmaz.
            var debt = await debts.GetAsync(point.OpenSubscriptionId!.Value, ct);
            if (debt.OverdueAmount > 0)
            {
                return Conflict(string.Create(CultureInfo.InvariantCulture, $"The overdue debt ({debt.OverdueAmount:0.00}) must be paid before reconnection."));
            }

            subscriptionId = point.OpenSubscriptionId;
        }

        if (await db.WorkOrders.AnyAsync(x => x.ConsumptionPointId == pointId && x.Type == type
                && (x.Status == WorkOrderStatus.Open || x.Status == WorkOrderStatus.Assigned || x.Status == WorkOrderStatus.InProgress), ct))
        {
            return Conflict("There is already an open work order of this type for the consumption point.");
        }

        var workOrder = WorkOrder.Create(
            type, pointId, request.Priority, request.Reason, request.Description, request.PlannedDate,
            userId, clock.GetUtcNow(), subscriptionId, requiresApproval);

        db.WorkOrders.Add(workOrder);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("There is already an open work order of this type for the consumption point.");
        }

        return Created($"/work-orders/{workOrder.Id}", WorkOrderResponse.From(workOrder));
    }
}
