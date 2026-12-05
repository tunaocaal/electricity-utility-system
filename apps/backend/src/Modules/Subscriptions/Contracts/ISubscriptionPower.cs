namespace Kcetas.Subscriptions.Contracts;

// Saha kesme / açma iş emirlerinin sözleşmeye etkisi (iş emirleri bildirir). İkisi de idempotent:
// tekrar çağrılırsa (zaten askıda / zaten aktif) bir şey yapmaz.
public interface ISubscriptionPower
{
    Task SuspendAsync(Guid subscriptionId, CancellationToken ct);
    Task ResumeAsync(Guid subscriptionId, CancellationToken ct);
}
