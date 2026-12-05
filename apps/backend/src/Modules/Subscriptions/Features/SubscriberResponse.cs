using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Features;

// API'den dışarı çıkan abone. Türe göre bazı alanlar null (bireyselde CompanyName/TaxNumber...).
public sealed record SubscriberResponse(
    Guid Id,
    SubscriberType Type,
    string DisplayName,
    string? FirstName,
    string? LastName,
    string? NationalId,
    string? CompanyName,
    string? TaxNumber,
    string? Phone,
    string? Email,
    DateTimeOffset CreatedAt,
    Guid CreatedByUserId)
{
    public static SubscriberResponse From(Subscriber s) => new(
        s.Id, s.Type, s.DisplayName, s.FirstName, s.LastName, s.NationalId,
        s.CompanyName, s.TaxNumber, s.Phone, s.Email, s.CreatedAt, s.CreatedByUserId);
}
