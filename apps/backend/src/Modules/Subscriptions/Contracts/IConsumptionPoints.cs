namespace Kcetas.Subscriptions.Contracts;

// The question other modules ask about consumption points (work orders: "does the point exist, is it closed?").
public interface IConsumptionPoints
{
    // null if not found.
    Task<ConsumptionPointInfo?> FindAsync(Guid consumptionPointId, CancellationToken ct);
}

// The exposed summary. The status enum is Subscriptions' internal business; only the needed
// information goes out. OpenSubscriptionId / OpenSubscriptionStatus: the open (not terminated)
// contract at the point; null if none.
public sealed record ConsumptionPointInfo(
    Guid Id, string UniqueCode, int DistrictId, string Address, bool IsClosed,
    Guid? OpenSubscriptionId = null, string? OpenSubscriptionStatus = null,
    // SAH-07: disconnection protection of the open contract's subscriber ("None" / "ManualApproval" / "Blocked").
    string? SubscriberProtection = null);
