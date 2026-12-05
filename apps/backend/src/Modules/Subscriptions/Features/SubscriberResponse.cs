using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Features;

// API'den dışarı çıkan abone. Türe göre bazı alanlar null (bireyselde CompanyName/TaxNumber...).
// IsMasked = true ise kimlik/iletişim alanları maskeli (çağıranın kişisel veri yetkisi yok).
public sealed record SubscriberResponse(
    Guid Id,
    long Number,
    SubscriberType Type,
    string DisplayName,
    string? FirstName,
    string? LastName,
    string? NationalId,
    string? CompanyName,
    string? TaxNumber,
    string? Phone,
    string? Email,
    string? MailingAddress,
    bool SmsConsent,
    bool EmailConsent,
    bool IsMasked,
    bool IsSynthetic,
    DisconnectionProtection Protection,
    string? ProtectionReason,
    DateTimeOffset CreatedAt,
    Guid CreatedByUserId)
{
    // canViewPersonalData: User.CanViewPersonalData() (Auth.Contracts). Karar Auth'ta, uygulama burada.
    public static SubscriberResponse From(Subscriber s, bool canViewPersonalData)
    {
        var mask = !canViewPersonalData;

        return new SubscriberResponse(
            s.Id, s.Number, s.Type, s.DisplayName, s.FirstName, s.LastName,
            mask ? PersonalDataMask.Id(s.NationalId) : s.NationalId,
            s.CompanyName,
            // VKN bir şirketin vergi numarası; tüzel kişide kişisel veri sayılmaz ama tutarlılık için o da maskeli.
            mask ? PersonalDataMask.Id(s.TaxNumber) : s.TaxNumber,
            mask ? PersonalDataMask.Phone(s.Phone) : s.Phone,
            mask ? PersonalDataMask.Email(s.Email) : s.Email,
            mask ? PersonalDataMask.Text(s.MailingAddress) : s.MailingAddress,
            s.SmsConsent, s.EmailConsent, mask, s.IsSynthetic, s.Protection,
            // Koruma gerekçesi sağlık bilgisi içerebilir (KVKK'da özel nitelikli veri): yetkisi olmayana gizli.
            // Koruma DÜZEYİ ise görünür kalır; saha / faturalama kesme kararında bunu bilmeli.
            mask ? PersonalDataMask.Text(s.ProtectionReason) : s.ProtectionReason,
            s.CreatedAt, s.CreatedByUserId);
    }
}
