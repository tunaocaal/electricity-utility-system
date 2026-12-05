namespace Kcetas.WorkOrders.Contracts;

// Other modules opening work orders (Subscriptions: final reading on termination, ABN-06).
public interface IWorkOrderRequests
{
    // No new one is opened if there is no meter installed at the point or an open work order of the
    // same type already exists (idempotent): the Id of the existing / new one is returned; null if
    // there is no meter.
    Task<Guid?> RequestFinalReadingAsync(Guid consumptionPointId, Guid subscriptionId, Guid requestedByUserId, CancellationToken ct);
}

// Other modules asking about open work orders (when closing a consumption point, 4.1.3).
public interface IOpenWorkOrders
{
    Task<bool> AnyOpenAtAsync(Guid consumptionPointId, CancellationToken ct);
}
