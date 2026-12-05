using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Features;

// The subscriber as it leaves the API. Some fields are null depending on the type (CompanyName/TaxNumber for individuals...).
// IsMasked = true: identity/contact fields are masked (the caller has no personal data rights).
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
    // canViewPersonalData: User.CanViewPersonalData() (Auth.Contracts). The decision is in Auth, it is applied here.
    public static SubscriberResponse From(Subscriber s, bool canViewPersonalData)
    {
        var mask = !canViewPersonalData;

        return new SubscriberResponse(
            s.Id, s.Number, s.Type, s.DisplayName, s.FirstName, s.LastName,
            mask ? PersonalDataMask.Id(s.NationalId) : s.NationalId,
            s.CompanyName,
            // A tax number belongs to a company; for a legal entity it is not personal data, but it is masked too for consistency.
            mask ? PersonalDataMask.Id(s.TaxNumber) : s.TaxNumber,
            mask ? PersonalDataMask.Phone(s.Phone) : s.Phone,
            mask ? PersonalDataMask.Email(s.Email) : s.Email,
            mask ? PersonalDataMask.Text(s.MailingAddress) : s.MailingAddress,
            s.SmsConsent, s.EmailConsent, mask, s.IsSynthetic, s.Protection,
            // The protection reason may contain health information (special category data under KVKK): hidden
            // from users without the right. The protection LEVEL stays visible; field / billing staff need it
            // for disconnection decisions.
            mask ? PersonalDataMask.Text(s.ProtectionReason) : s.ProtectionReason,
            s.CreatedAt, s.CreatedByUserId);
    }
}
