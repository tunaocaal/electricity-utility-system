using System.ComponentModel.DataAnnotations;
using Kcetas.Auth.Contracts;
using Kcetas.Billing.Contracts;
using Kcetas.Documents.Contracts;
using Kcetas.Settings.Contracts;
using Kcetas.Subscriptions.Contracts;
using Kcetas.Meters.Contracts;
using Kcetas.WorkOrders.Domain;
using Kcetas.WorkOrders.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.WorkOrders.Features.WorkOrderActions;

public sealed record AssignWorkOrderRequest([Required] Guid? UserId);

public sealed record ReasonRequest([Required, MaxLength(WorkOrder.ReasonTextMaxLength)] string Reason);

public sealed record CompleteWorkOrderRequest(
    Guid? NewMeterId,
    [MaxLength(WorkOrder.SealNumberMaxLength)] string? SealNumber,
    [Range(0, 99_999_999)] decimal? InitialReading,
    [Range(0, 99_999_999)] decimal? FinalReading,
    [MaxLength(WorkOrder.ReportNumberMaxLength)] string? ReportNumber,
    [MaxLength(WorkOrder.DescriptionMaxLength)] string? Note)
{
    public WorkOrderResult ToResult() => new(NewMeterId, SealNumber, InitialReading, FinalReading, ReportNumber, Note);
}

// Work order steps:
//   POST /work-orders/{id}/assign    { userId }  -> assign (Admin, field supervisor)
//   POST /work-orders/{id}/start                -> I am in the field (the assignee)
//   POST /work-orders/{id}/complete  { result }  -> complete; the result is applied to Meters (the assignee)
//   POST /work-orders/{id}/fail      { reason }  -> could not be done (the assignee)
//   POST /work-orders/{id}/cancel    { reason }  -> cancel (Admin, field supervisor)
[ApiController]
[Route("work-orders/{id:guid}")]
[Authorize]
public class WorkOrderActionsController(
    WorkOrdersDbContext db,
    IUsers users,
    IMeterOperations meters,
    ISubscriptionPower power,
    IServiceCharges charges,
    IClosingInvoices closingInvoices,
    IDocuments documents,
    ISystemParameters parameters,
    TimeProvider clock) : ControllerBase
{
    [HttpPost("assign")]
    [Authorize(Policy = AuthPolicies.ManageWorkOrders)]
    public async Task<IActionResult> Assign(Guid id, AssignWorkOrderRequest request, CancellationToken ct)
    {
        if (!await users.ExistsAsync(request.UserId!.Value, ct))
        {
            ModelState.AddModelError(nameof(request.UserId), "User not found.");
            return ValidationProblem(ModelState);
        }

        return await Act(id, (w, _, now) => w.Assign(request.UserId!.Value, now), ct);
    }

    // SAH-07: the field supervisor approves the disconnection of a protected subscriber.
    [HttpPost("approve")]
    [Authorize(Policy = AuthPolicies.ManageWorkOrders)]
    public Task<IActionResult> Approve(Guid id, CancellationToken ct) =>
        Act(id, (w, user, now) => w.Approve(user, now), ct);

    [HttpPost("start")]
    public Task<IActionResult> Start(Guid id, CancellationToken ct) =>
        Act(id, (w, user, now) => w.Start(user, now), ct);

    [HttpPost("fail")]
    public Task<IActionResult> Fail(Guid id, ReasonRequest request, CancellationToken ct) =>
        Act(id, (w, user, now) => w.Fail(request.Reason, user, now), ct);

    [HttpPost("cancel")]
    [Authorize(Policy = AuthPolicies.ManageWorkOrders)]
    public Task<IActionResult> Cancel(Guid id, ReasonRequest request, CancellationToken ct) =>
        Act(id, (w, _, now) => w.Cancel(request.Reason, now), ct);

    [HttpPost("complete")]
    public async Task<IActionResult> Complete(Guid id, CompleteWorkOrderRequest request, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var workOrder = await db.WorkOrders.FirstOrDefaultAsync(x => x.Id == id, ct);

        if (workOrder is null)
        {
            return NotFound();
        }

        if (workOrder.Status != WorkOrderStatus.InProgress)
        {
            return Conflict($"Cannot complete a work order that is {workOrder.Status}.");
        }

        if (workOrder.AssignedToUserId != userId)
        {
            return Forbid();
        }

        // 1) Required fields by type (SAH-REQ-03).
        var result = request.ToResult();

        foreach (var (field, error) in workOrder.ValidateResult(result))
        {
            ModelState.AddModelError(field, error);
        }

        // Requirement 5.x: a field photo for installation, replacement, removal and disconnection (enabled by a parameter).
        if (WorkOrder.NeedsPhoto(workOrder.Type) && (await parameters.GetAsync(ct)).RequireFieldPhoto
            && await documents.CountAsync(DocumentOwnerType.WorkOrder, workOrder.Id, [DocumentKind.MeterPhoto], ct) == 0)
        {
            ModelState.AddModelError("Photo", "Upload a photo (POST /documents, kind MeterPhoto) before completing this work order.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        // 2) Apply the result to Meters (one transaction inside Meters, idempotent by work order Id).
        var now = clock.GetUtcNow();
        var outcome = await ApplyToMeters(workOrder, result, userId, now, ct);

        if (!outcome.Succeeded)
        {
            // The work order stays "in the field": the staff member fixes the data and tries again or marks it "failed".
            return outcome.Status switch
            {
                MeterOperationStatus.MeterNotFound => ValidationProblemFor(nameof(request.NewMeterId), "Meter not found."),
                MeterOperationStatus.InvalidReading => ValidationProblemFor("Reading", outcome.Error ?? "Invalid reading."),
                _ => Conflict(outcome.Error ?? outcome.Status.ToString())
            };
        }

        // 3) Close the work order. If this save fails (connection dropped etc.) retrying is safe:
        //    when Meters sees the same work order a second time it says AlreadyApplied and does nothing twice.
        workOrder.Complete(result, userId, now);
        await db.SaveChangesAsync(ct);

        return Ok(WorkOrderResponse.From(workOrder));
    }

    private Task<MeterOperationResult> ApplyToMeters(WorkOrder w, WorkOrderResult r, Guid userId, DateTimeOffset now, CancellationToken ct) =>
        w.Type switch
        {
            WorkOrderType.MeterInstallation => meters.InstallAsync(new InstallMeterCommand(
                w.Id, r.NewMeterId!.Value, w.ConsumptionPointId, r.SealNumber!, r.InitialReading!.Value, now, userId), ct),

            WorkOrderType.MeterRemoval => meters.RemoveAsync(new RemoveMeterCommand(
                w.Id, w.ConsumptionPointId, r.FinalReading!.Value, now, userId), ct),

            WorkOrderType.MeterReplacement => meters.ReplaceAsync(new ReplaceMeterCommand(
                w.Id, w.ConsumptionPointId, r.FinalReading!.Value, r.NewMeterId!.Value, r.SealNumber!,
                r.InitialReading!.Value, now, userId), ct),

            WorkOrderType.Disconnection => Disconnect(w, r, userId, now, ct),

            WorkOrderType.Reconnection => Reconnect(w, r, ct),

            WorkOrderType.FinalReading => FinalReading(w, r, userId, now, ct),

            _ => throw new InvalidOperationException($"Unknown work order type {w.Type}.")
        };

    // Disconnection: disconnection index + seal (Meters) -> suspend the contract (Subscriptions).
    // Every step is idempotent; if one fails the work order stays "in the field" and completing
    // again is safe.
    private async Task<MeterOperationResult> Disconnect(WorkOrder w, WorkOrderResult r, Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        var reading = await meters.RecordDisconnectionAsync(
            new DisconnectionCommand(w.Id, w.ConsumptionPointId, r.FinalReading!.Value, r.SealNumber!, now, userId), ct);

        if (!reading.Succeeded) return reading;

        await power.SuspendAsync(w.SubscriptionId!.Value, ct);
        return reading;
    }

    // Reconnection: seal (Meters) -> contract active (Subscriptions) -> reconnection fee (Billing, SAH-06).
    private async Task<MeterOperationResult> Reconnect(WorkOrder w, WorkOrderResult r, CancellationToken ct)
    {
        var seal = await meters.ResealAsync(w.ConsumptionPointId, r.SealNumber!, ct);
        if (!seal.Succeeded) return seal;

        await power.ResumeAsync(w.SubscriptionId!.Value, ct);
        await charges.AddReconnectionFeeAsync(w.SubscriptionId!.Value, w.Id, ct);

        return seal;
    }

    // Final reading (ABN-06): Final reading (Meters) -> closing invoice (Billing, "calculated", waits for
    // approval). If no invoice is created (e.g. one is already waiting for approval) the work order is still
    // completed; the invoice can be issued by hand.
    private async Task<MeterOperationResult> FinalReading(WorkOrder w, WorkOrderResult r, Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        var reading = await meters.RecordFinalReadingAsync(new FinalReadingCommand(w.Id, w.ConsumptionPointId, r.FinalReading!.Value, now, userId), ct);
        if (!reading.Succeeded) return reading;

        await closingInvoices.CreateAsync(w.SubscriptionId!.Value, now, userId, ct);
        return reading;
    }

    private IActionResult ValidationProblemFor(string field, string error)
    {
        ModelState.AddModelError(field, error);
        return ValidationProblem(ModelState);
    }

    // Shared skeleton for simple steps: load, call the domain method, save.
    private async Task<IActionResult> Act(Guid id, Action<WorkOrder, Guid, DateTimeOffset> action, CancellationToken ct)
    {
        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        var workOrder = await db.WorkOrders.FirstOrDefaultAsync(x => x.Id == id, ct);

        if (workOrder is null)
        {
            return NotFound();
        }

        try
        {
            action(workOrder, userId, clock.GetUtcNow());
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException e)
        {
            return Conflict(e.Message);
        }

        await db.SaveChangesAsync(ct);

        return Ok(WorkOrderResponse.From(workOrder));
    }
}
