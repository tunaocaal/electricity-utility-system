namespace Kcetas.WorkOrders.Contracts;

// Diğer modüllerin iş emri açması (Subscriptions: fesihte son okuma, ABN-06).
public interface IWorkOrderRequests
{
    // Noktada takılı sayaç yoksa ya da aynı türde açık iş emri zaten varsa yenisi açılmaz (idempotent):
    // var olanın / yeninin Id'si döner; sayaç yoksa null.
    Task<Guid?> RequestFinalReadingAsync(Guid consumptionPointId, Guid subscriptionId, Guid requestedByUserId, CancellationToken ct);
}

// Diğer modüllerin açık iş emri sorusu (tüketim noktası kapatılırken, 4.1.3).
public interface IOpenWorkOrders
{
    Task<bool> AnyOpenAtAsync(Guid consumptionPointId, CancellationToken ct);
}
