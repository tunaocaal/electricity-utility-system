namespace Kcetas.Meters.Contracts;

// Okumalar hakkında diğer modüllerin sorduğu sorular ve faturalamanın verdiği komutlar.
public interface IMeterReadings
{
    // Noktada ŞU AN takılı sayacın en son geçerli (onaylı, değeri olan) okuması; yoksa null.
    Task<ValidReading?> FindLatestValidAtAsync(Guid consumptionPointId, CancellationToken ct);

    // Tek okuma (Id ile); yoksa null.
    Task<ValidReading?> FindAsync(Guid readingId, CancellationToken ct);

    // Noktada "after"dan SONRA alınmış tüm okumalar (her durumda), eskiden yeniye. Faturalama
    // dönemi buradan kurar: onaylıların tüketimini toplar, bekleyen varsa durur.
    Task<IReadOnlyList<PeriodReading>> ListAtPointAfterAsync(Guid consumptionPointId, DateTimeOffset after, CancellationToken ct);

    // Fatura onaylandı: bu okumalar "faturaya aktarıldı". Aynı fatura için tekrar çağrılabilir (idempotent).
    Task MarkBilledAsync(Guid invoiceId, IReadOnlyCollection<Guid> readingIds, CancellationToken ct);

    // Fatura iptal edildi: o faturanın okumaları yeniden faturalanabilir.
    Task UnmarkBilledAsync(Guid invoiceId, CancellationToken ct);
}

public sealed record ValidReading(Guid ReadingId, Guid MeterId, decimal Value, DateTimeOffset ReadAt);

// Status: "PendingReview" / "Approved" / "Rejected" / "Billed" (Meters'ın iç enum'unun adı).
public sealed record PeriodReading(
    Guid ReadingId, Guid MeterId, string Type, string Status, decimal? Value, decimal? Consumption, DateTimeOffset ReadAt);
