namespace Kcetas.Notifications.Contracts;

public enum NotificationKind
{
    DisconnectionWarning,   // son ödeme geçti: kesme uyarısı (zorunlu bildirim)
    PaymentReceived,        // ödeme alındı
    EnergyRestored,         // borç kapandı, enerji verildi
    ComplaintResolved       // itiraz / şikâyet sonuçlandı (zorunlu bilgilendirme)
}

// Diğer modüllerin aboneye bildirim göndermesi için.
public interface INotifier
{
    // Mandatory: yasal / operasyonel zorunlu bildirim (kesme uyarısı gibi): izin aranmaz, telefona SMS gider.
    // Değilse sadece abonenin izin verdiği kanallardan gider.
    // RelatedId: bildirimin konusu (fatura, iş emri). Aynı tür + konu + kanal için ikinci bildirim gönderilmez.
    Task<NotifyResult> NotifyAsync(NotificationRequest request, CancellationToken ct);
}

public sealed record NotificationRequest(Guid SubscriberId, NotificationKind Kind, Guid RelatedId, string Message, bool Mandatory);

// Sent: gönderilen kanal sayısı (0 = iletişim bilgisi / izin yok).
public sealed record NotifyResult(int Sent, int AlreadySent);
