namespace Kcetas.Meters.Contracts;

// Okumalar hakkında diğer modüllerin sorduğu sorular (Subscriptions: başlangıç endeksi;
// ileride Billing: dönem okumaları).
public interface IMeterReadings
{
    // Noktada ŞU AN takılı sayacın en son geçerli (onaylı, değeri olan) okuması; yoksa null.
    Task<ValidReading?> FindLatestValidAtAsync(Guid consumptionPointId, CancellationToken ct);
}

public sealed record ValidReading(Guid ReadingId, Guid MeterId, decimal Value, DateTimeOffset ReadAt);
