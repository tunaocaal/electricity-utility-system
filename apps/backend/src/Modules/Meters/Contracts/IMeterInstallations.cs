namespace Kcetas.Meters.Contracts;

// Operations the Meters module exposes to other modules: install / remove a meter at a
// consumption point, and which meter is installed at a point. This time there are COMMANDS, not
// only questions: the calling module (Subscriptions) tells Meters "do this", and Meters still
// changes the meter's state. Nobody else writes to the meters schema.
public interface IMeterInstallations
{
    Task<InstallMeterResult> InstallAsync(Guid meterId, Guid consumptionPointId, CancellationToken ct);

    // Removes the meter installed at the point. false if there is none.
    Task<bool> RemoveFromAsync(Guid consumptionPointId, CancellationToken ct);

    // The meter installed at the point; null if none.
    Task<InstalledMeter?> FindInstalledAtAsync(Guid consumptionPointId, CancellationToken ct);
}

// A result instead of an exception: "the meter is not in stock" is not an error but an
// expected business case; the caller picks the right HTTP response for each.
public enum InstallMeterResult
{
    Installed,
    MeterNotFound,
    MeterNotInStock,
    PointAlreadyHasMeter
}

public sealed record InstalledMeter(Guid MeterId, string SerialNumber, DateTimeOffset InstalledAt);
