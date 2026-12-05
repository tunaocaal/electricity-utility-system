namespace Kcetas.Meters.Contracts;

// Saha iş emirlerinin (WorkOrders) sonuçlarını Meters'a işlemesi için komutlar.
// Her komut Meters içinde TEK transaction'dır ve iş emri Id'siyle IDEMPOTENT'tir: aynı iş emri
// ikinci kez gelirse hiçbir şey yapılmaz, AlreadyApplied döner. Neden gerekli: WorkOrders önce
// burayı çağırıp sonra kendi kaydını yazıyor; arada hata olursa tekrar denendiğinde sayaç iki kez
// takılmaya / endeks iki kez yazılmaya çalışılmasın.
public interface IMeterOperations
{
    // Bağlama: depodaki sayacı tak + mühür + ilk endeks (Initial).
    Task<MeterOperationResult> InstallAsync(InstallMeterCommand command, CancellationToken ct);

    // Sökme: son endeks (Final) + sök.
    Task<MeterOperationResult> RemoveAsync(RemoveMeterCommand command, CancellationToken ct);

    // Değişim: eski sayacın son endeksi + sök, yeni sayacı tak + mühür + ilk endeks (ikisi de MeterChange).
    Task<MeterOperationResult> ReplaceAsync(ReplaceMeterCommand command, CancellationToken ct);

    // Kesme: kesme anındaki endeks (Disconnection) + mühür (SAH-03).
    Task<MeterOperationResult> RecordDisconnectionAsync(DisconnectionCommand command, CancellationToken ct);

    // Son okuma (fesih, ABN-06): Final tipinde okuma; sayaç yerinde kalır.
    Task<MeterOperationResult> RecordFinalReadingAsync(FinalReadingCommand command, CancellationToken ct);

    // Açma: sayaca yeni mühür. Aynı mühürle tekrar çağrılabilir (doğası gereği idempotent).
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
    AlreadyApplied,      // bu iş emri zaten işlenmiş: başarı say
    MeterNotFound,
    MeterNotInStock,
    PointAlreadyHasMeter,
    NoMeterAtPoint,
    InvalidReading       // örn. son endeks önceki okumadan küçük; Error'da ayrıntı
}

public sealed record MeterOperationResult(MeterOperationStatus Status, string? Error = null)
{
    public bool Succeeded => Status is MeterOperationStatus.Done or MeterOperationStatus.AlreadyApplied;
}
