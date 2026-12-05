using Kcetas.Settings.Contracts;
using Kcetas.Billing.Contracts;
using Kcetas.Billing.Domain;
using Kcetas.Billing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kcetas.Billing.Integration;

internal sealed class ServiceCharges(BillingDbContext db, ISystemParameters parameters, TimeProvider clock) : IServiceCharges
{
    public async Task AddReconnectionFeeAsync(Guid subscriptionId, Guid workOrderId, CancellationToken ct)
    {
        if (await db.ServiceCharges.AnyAsync(x => x.SourceWorkOrderId == workOrderId, ct))
        {
            return;   // bu iş emrinin bedeli zaten eklendi
        }

        db.ServiceCharges.Add(ServiceCharge.Create(subscriptionId, ServiceChargeType.ReconnectionFee,
            "Kesme-bağlama bedeli", (await parameters.GetAsync(ct)).ReconnectionFee, workOrderId, clock.GetUtcNow()));

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();   // aynı anda başka bir çağrı ekledi
        }
    }
}
