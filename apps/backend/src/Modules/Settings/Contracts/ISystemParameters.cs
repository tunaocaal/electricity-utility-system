namespace Kcetas.Settings.Contracts;

// Gereksinim 10.2: işletme parametreleri koddan değil parametre tablosundan okunur.
// Modüller bu sözleşmeyi kullanır; değerler Admin tarafından PUT /parameters/{key} ile değiştirilir.
public sealed record SystemParameters(
    int DueDays,                        // fatura tarihinden son ödeme tarihine gün
    int DisconnectionWaitBusinessDays,  // kesme uyarısından sonra beklenen iş günü
    decimal ReconnectionFee,            // kesme-bağlama bedeli (TL, KDV hariç)
    decimal HighConsumptionFactor,      // günlük tüketim ortalamanın bu katını aşarsa anomali
    int OutboxMaxAttempts,              // entegrasyon mesajı en fazla kaç kez denenir
    bool RequireFieldPhoto,             // bağlama/değişim/sökme/kesme iş emri fotoğrafsız tamamlanamaz
    int ComplaintResponseDays);         // itiraz / şikâyete en geç kaç günde cevap verilir

public interface ISystemParameters
{
    Task<SystemParameters> GetAsync(CancellationToken ct = default);
}
