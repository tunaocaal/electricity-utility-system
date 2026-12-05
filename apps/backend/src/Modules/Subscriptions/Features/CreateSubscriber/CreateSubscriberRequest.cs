using System.ComponentModel.DataAnnotations;
using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Features.CreateSubscriber;

// Bireysel: { "type": "Individual", "firstName", "lastName", "nationalId", ... }
// Kurumsal: { "type": "Corporate", "companyName", "taxNumber", ... }
//
// IValidatableObject: attribute'larla yazılamayan, alanlar arası kurallar ("tür Individual ise
// TCKN zorunlu") için. [ApiController] attribute'lardan sonra Validate'i de çağırır; hata varsa
// controller metoduna hiç gelinmez, alan alan 400 döner.
public sealed record CreateSubscriberRequest(
    [Required] SubscriberType? Type,
    [MaxLength(Subscriber.NameMaxLength)] string? FirstName,
    [MaxLength(Subscriber.NameMaxLength)] string? LastName,
    string? NationalId,
    [MaxLength(Subscriber.CompanyNameMaxLength)] string? CompanyName,
    string? TaxNumber,
    [MaxLength(Subscriber.PhoneMaxLength)] string? Phone,
    [EmailAddress, MaxLength(Subscriber.EmailMaxLength)] string? Email) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Type == SubscriberType.Individual)
        {
            if (string.IsNullOrWhiteSpace(FirstName))
                yield return new("First name is required for individuals.", [nameof(FirstName)]);

            if (string.IsNullOrWhiteSpace(LastName))
                yield return new("Last name is required for individuals.", [nameof(LastName)]);

            if (!TurkishIds.IsValidNationalId(NationalId?.Trim()))
                yield return new("National id is not valid.", [nameof(NationalId)]);

            if (!string.IsNullOrWhiteSpace(CompanyName) || !string.IsNullOrWhiteSpace(TaxNumber))
                yield return new("Company name and tax number are only for corporate subscribers.", [nameof(CompanyName), nameof(TaxNumber)]);
        }
        else if (Type == SubscriberType.Corporate)
        {
            if (string.IsNullOrWhiteSpace(CompanyName))
                yield return new("Company name is required for corporate subscribers.", [nameof(CompanyName)]);

            if (!TurkishIds.IsValidTaxNumber(TaxNumber?.Trim()))
                yield return new("Tax number is not valid.", [nameof(TaxNumber)]);

            if (!string.IsNullOrWhiteSpace(FirstName) || !string.IsNullOrWhiteSpace(LastName) || !string.IsNullOrWhiteSpace(NationalId))
                yield return new("First name, last name and national id are only for individuals.", [nameof(FirstName), nameof(LastName), nameof(NationalId)]);
        }
    }
}
