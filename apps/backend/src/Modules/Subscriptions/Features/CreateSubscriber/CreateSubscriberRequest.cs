using System.ComponentModel.DataAnnotations;
using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Features.CreateSubscriber;

// Individual: { "type": "Individual", "firstName", "lastName", "nationalId", "phone", ... }
// Corporate:  { "type": "Corporate", "companyName", "taxNumber", ... }
// || IValidatableObject: for cross-field rules that attributes cannot express ("national id is required when the type is
// Individual"). [ApiController] calls Validate after the attributes; if there are errors the controller method is
// never reached and 400 is returned per field.
public sealed record CreateSubscriberRequest(
    [Required] SubscriberType? Type,
    [MaxLength(Subscriber.NameMaxLength)] string? FirstName,
    [MaxLength(Subscriber.NameMaxLength)] string? LastName,
    string? NationalId,
    [MaxLength(Subscriber.CompanyNameMaxLength)] string? CompanyName,
    string? TaxNumber,
    // Contact is mandatory (requirement 4.1.2): phone required, email optional.
    [Required, MaxLength(Subscriber.PhoneMaxLength)] string Phone,
    [EmailAddress, MaxLength(Subscriber.EmailMaxLength)] string? Email,
    [MaxLength(Subscriber.MailingAddressMaxLength)] string? MailingAddress,
    bool SmsConsent = false,
    bool EmailConsent = false,
    // GUV-REQ-03: mandatory confirmation in the demo environment ("the data I entered does not belong to a real person").
    bool SyntheticDataConfirmed = false) : IValidatableObject
{
    public Contact ToContact() => new(Phone, Email, MailingAddress, SmsConsent, EmailConsent);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Phone) && !Subscriber.IsPhone(Phone.Trim()))
            yield return new("Phone must have 10 to 13 digits.", [nameof(Phone)]);

        if (EmailConsent && string.IsNullOrWhiteSpace(Email))
            yield return new("Email consent needs an email address.", [nameof(EmailConsent)]);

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
