using Kcetas.Settings.Contracts;
using Kcetas.Settings.Domain;
using Kcetas.Settings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Settings.Integration;

// One small query (a handful of rows). Read once per request (scoped); a change takes effect on the next request.
internal sealed class SystemParametersReader(SettingsDbContext db) : ISystemParameters
{
    private SystemParameters? _cached;

    public async Task<SystemParameters> GetAsync(CancellationToken ct = default)
    {
        if (_cached is not null) return _cached;

        var values = await db.Parameters.AsNoTracking().ToDictionaryAsync(x => x.Key, x => x.Value, ct);

        // A parameter missing from the table (newly added, migration forgotten) falls back to its default.
        decimal Value(string key) => values.TryGetValue(key, out var v) ? v : ParameterKeys.Find(key)!.Default;

        return _cached = new SystemParameters(
            DueDays: (int)Value(ParameterKeys.DueDays),
            DisconnectionWaitBusinessDays: (int)Value(ParameterKeys.DisconnectionWaitBusinessDays),
            ReconnectionFee: Value(ParameterKeys.ReconnectionFee),
            HighConsumptionFactor: Value(ParameterKeys.HighConsumptionFactor),
            OutboxMaxAttempts: (int)Value(ParameterKeys.OutboxMaxAttempts),
            RequireFieldPhoto: Value(ParameterKeys.RequireFieldPhoto) == 1,
            ComplaintResponseDays: (int)Value(ParameterKeys.ComplaintResponseDays));
    }
}
