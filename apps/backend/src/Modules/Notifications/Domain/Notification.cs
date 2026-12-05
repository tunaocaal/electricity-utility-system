using Kcetas.Notifications.Contracts;

namespace Kcetas.Notifications.Domain;

public enum NotificationChannel
{
    Sms,
    Email
}

// Gönderilen bildirimin kaydı (gereksinim 5.3: "bildirim kanalı, tarih/saat ve teslim sonucu loglanır").
// Alıcı maskeli saklanır: log KVKK'ya takılmasın; gönderim anında tam adres kullanılır, saklanmaz.
public sealed class Notification
{
    public const int MessageMaxLength = 1000;

    public Guid Id { get; private set; }
    public Guid SubscriberId { get; private set; }
    public NotificationKind Kind { get; private set; }
    public NotificationChannel Channel { get; private set; }
    public Guid RelatedId { get; private set; }
    public string MaskedRecipient { get; private set; } = "";
    public string Message { get; private set; } = "";

    // Aynı tür + konu + kanal için tek bildirim (unique).
    public string IdempotencyKey { get; private set; } = "";

    public string DeliveryResult { get; private set; } = "";   // mock sağlayıcının cevabı
    public DateTimeOffset SentAt { get; private set; }

    private Notification() { }

    public static Notification Sent(Guid subscriberId, NotificationKind kind, NotificationChannel channel, Guid relatedId,
        string maskedRecipient, string message, string deliveryResult, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        if (message.Length > MessageMaxLength) message = message[..MessageMaxLength];

        return new Notification
        {
            Id = Guid.CreateVersion7(),
            SubscriberId = subscriberId,
            Kind = kind,
            Channel = channel,
            RelatedId = relatedId,
            MaskedRecipient = maskedRecipient,
            Message = message,
            IdempotencyKey = Key(kind, relatedId, channel),
            DeliveryResult = deliveryResult,
            SentAt = now
        };
    }

    public static string Key(NotificationKind kind, Guid relatedId, NotificationChannel channel) => $"{kind}:{relatedId:N}:{channel}";

    // Kanal seçimi (saf fonksiyon, test edilebilir).
    public static IReadOnlyList<NotificationChannel> ChannelsFor(bool mandatory, string? phone, string? email, bool smsConsent, bool emailConsent)
    {
        var channels = new List<NotificationChannel>();

        if (!string.IsNullOrWhiteSpace(phone) && (mandatory || smsConsent)) channels.Add(NotificationChannel.Sms);
        if (!string.IsNullOrWhiteSpace(email) && emailConsent) channels.Add(NotificationChannel.Email);

        return channels;
    }
}
