namespace Kcetas.Meters.Contracts;

// Meters modülünün diğer modüllere açtığı işlemler: sayacı bir tüketim noktasına tak / sök,
// bir noktada hangi sayaç takılı.
// Bu sefer sadece soru değil KOMUT da var: çağıran modül (Subscriptions) Meters'a "şunu yap" der,
// sayacın durumunu yine Meters değiştirir. meters şemasına başka kimse yazmaz.
public interface IMeterInstallations
{
    Task<InstallMeterResult> InstallAsync(Guid meterId, Guid consumptionPointId, CancellationToken ct);

    // Noktadaki takılı sayacı söker. Takılı sayaç yoksa false.
    Task<bool> RemoveFromAsync(Guid consumptionPointId, CancellationToken ct);

    // Noktada takılı sayaç; yoksa null.
    Task<InstalledMeter?> FindInstalledAtAsync(Guid consumptionPointId, CancellationToken ct);
}

// Exception yerine sonuç: "sayaç depoda değil" bir hata değil, beklenen bir iş durumu;
// çağıran her birine uygun HTTP cevabını seçer.
public enum InstallMeterResult
{
    Installed,
    MeterNotFound,
    MeterNotInStock,
    PointAlreadyHasMeter
}

public sealed record InstalledMeter(Guid MeterId, string SerialNumber, DateTimeOffset InstalledAt);
