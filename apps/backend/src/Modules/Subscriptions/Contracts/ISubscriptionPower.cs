namespace Kcetas.Subscriptions.Contracts;

// Effect of field disconnection / reconnection work orders on the contract (work orders report
// it). Both are idempotent: calling again (already suspended / already active) does nothing.
public interface ISubscriptionPower
{
    Task SuspendAsync(Guid subscriptionId, CancellationToken ct);
    Task ResumeAsync(Guid subscriptionId, CancellationToken ct);
}
