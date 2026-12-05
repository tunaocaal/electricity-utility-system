namespace Kcetas.Meters.Contracts;

// Commands for work orders (WorkOrders) to apply their results to Meters. Each command is a
// SINGLE transaction inside Meters and IDEMPOTENT by work order Id: if the same work order comes
// again nothing is done and AlreadyApplied is returned. Why: WorkOrders calls this first and then
// saves its own record; if something fails in between, a retry must not install the meter twice /
// write the index twice.
public interface IMeterOperations
{
    // Installation: install the meter from stock + seal + initial index (Initial).
    Task<MeterOperationResult> InstallAsync(InstallMeterCommand command, CancellationToken ct);

    // Removal: final index (Final) + remove.
    Task<MeterOperationResult> RemoveAsync(RemoveMeterCommand command, CancellationToken ct);

    // Replacement: final index of the old meter + remove, install the new meter + seal + initial index (both MeterChange).
    Task<MeterOperationResult> ReplaceAsync(ReplaceMeterCommand command, CancellationToken ct);

    // Disconnection: the index at the moment of disconnection (Disconnection) + seal (SAH-03).
    Task<MeterOperationResult> RecordDisconnectionAsync(DisconnectionCommand command, CancellationToken ct);

    // Final reading (termination, ABN-06): a Final reading; the meter stays in place.
    Task<MeterOperationResult> RecordFinalReadingAsync(FinalReadingCommand command, CancellationToken ct);

    // Reconnection: a new seal on the meter. Can be called again with the same seal (idempotent by nature).
    Task<MeterOperationResult> ResealAsync(Guid consumptionPointId, string sealNumber, CancellationToken ct);
}

public sealed record FinalReadingCommand(Guid WorkOrderId, Guid ConsumptionPointId, decimal Reading, DateTimeOffset DoneAt, Guid DoneByUserId);

public sealed record DisconnectionCommand(
    Guid WorkOrderId, Guid ConsumptionPointId, decimal Reading, string SealNumber, DateTimeOffset DoneAt, Guid DoneByUserId);

public sealed record InstallMeterCommand(
    Guid WorkOrderId, Guid MeterId, Guid ConsumptionPointId, string SealNumber,
    decimal InitialReading, DateTimeOffset DoneAt, Guid DoneByUserId);

public sealed record RemoveMeterCommand(
    Guid WorkOrderId, Guid ConsumptionPointId, decimal FinalReading, DateTimeOffset DoneAt, Guid DoneByUserId);

public sealed record ReplaceMeterCommand(
    Guid WorkOrderId, Guid ConsumptionPointId, decimal OldMeterFinalReading,
    Guid NewMeterId, string SealNumber, decimal NewMeterInitialReading,
    DateTimeOffset DoneAt, Guid DoneByUserId);

public enum MeterOperationStatus
{
    Done,
    AlreadyApplied,      // this work order was already applied: treat as success
    MeterNotFound,
    MeterNotInStock,
    PointAlreadyHasMeter,
    NoMeterAtPoint,
    InvalidReading       // e.g. the final index is lower than the previous reading; details in Error
}

public sealed record MeterOperationResult(MeterOperationStatus Status, string? Error = null)
{
    public bool Succeeded => Status is MeterOperationStatus.Done or MeterOperationStatus.AlreadyApplied;
}
