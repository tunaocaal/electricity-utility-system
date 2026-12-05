using Kcetas.WorkOrders.Domain;

namespace Kcetas.WorkOrders.Features;

public sealed record WorkOrderResponse(
    Guid Id,
    long Number,
    WorkOrderType Type,
    WorkOrderStatus Status,
    WorkOrderPriority Priority,
    Guid ConsumptionPointId,
    Guid? SubscriptionId,
    bool RequiresApproval,
    DateTimeOffset? ApprovedAt,
    WorkOrderReason? Reason,
    string? Description,
    DateOnly? PlannedDate,
    Guid? AssignedToUserId,
    DateTimeOffset CreatedAt,
    Guid CreatedByUserId,
    DateTimeOffset? AssignedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt,
    Guid? NewMeterId,
    string? SealNumber,
    decimal? InitialReading,
    decimal? FinalReading,
    string? ReportNumber,
    string? ResultNote,
    string? FailureReason)
{
    public static WorkOrderResponse From(WorkOrder w) => new(
        w.Id, w.Number, w.Type, w.Status, w.Priority, w.ConsumptionPointId, w.SubscriptionId, w.RequiresApproval, w.ApprovedAt, w.Reason, w.Description,
        w.PlannedDate, w.AssignedToUserId, w.CreatedAt, w.CreatedByUserId, w.AssignedAt, w.StartedAt,
        w.FinishedAt, w.NewMeterId, w.SealNumber, w.InitialReading, w.FinalReading, w.ReportNumber,
        w.ResultNote, w.FailureReason);
}
