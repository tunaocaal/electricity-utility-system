namespace Kcetas.Subscriptions.Domain;

// SAH-07: disconnection protection for sensitive / exceptional consumers (life support equipment, hospital, elderly care...).
public enum DisconnectionProtection
{
    None,              // normal kurallar
    ManualApproval,    // a disconnection work order can be opened but not assigned until the field supervisor approves it
    Blocked            // no disconnection for debt
}

public enum SubscriberType
{
    Individual,  // individual: first name + last name + national id
    Corporate    // kurumsal: unvan + VKN
}

// Subscriber: the person or organisation using the electricity. A subscriber can have several contracts (at different consumption points); the information lives in one place.
// || The two types have different fields, so there are two separate factory methods. Which fields are set depends on
// the type: CompanyName/TaxNumber are always null for individuals, FirstName/LastName/NationalId always null for
// corporates. Only these two methods guard this rule.
public sealed class Subscriber
{
    public const int NameMaxLength = 100;
    public const int CompanyNameMaxLength = 250;
    public const int PhoneMaxLength = 20;
    public const int EmailMaxLength = 256;
    public const int MailingAddressMaxLength = 500;

    public Guid Id { get; private set; }

    // Subscriber number: the number people use (5000001...). From a sequence, filled on save.
    public long Number { get; private set; }

    public SubscriberType Type { get; private set; }

    public string? FirstName { get; private set; }
    public string? LastName { get; private set; }

    // National id: personal data (KVKK). Returned masked by the API to users without the right (see AuthRoles.CanViewPersonalData).
    public string? NationalId { get; private set; }

    public string? CompanyName { get; private set; }
    public string? TaxNumber { get; private set; }

    // Contact (requirement 4.1.2: mandatory). Phone required, email optional. The
    // column can be null: there are subscribers saved without a phone before this rule
    // existed.
    public string? Phone { get; private set; }
    public string? Email { get; private set; }

    // Mailing address: when it differs from the consumption point (the subscriber lives in another city).
    public string? MailingAddress { get; private set; }

    // Notification consents (KVKK / commercial messages): SMS and email separately. Without
    // consent, no non-informational message goes through that channel.
    public bool SmsConsent { get; private set; }
    public bool EmailConsent { get; private set; }

    // GUV-REQ-03: a record entered in the demo environment is marked with the person's "this is synthetic data" confirmation.
    public bool IsSynthetic { get; private set; }

    public void MarkSynthetic() => IsSynthetic = true;

    public DisconnectionProtection Protection { get; private set; }
    public string? ProtectionReason { get; private set; }
    public DateTimeOffset? ProtectionChangedAt { get; private set; }

    // A reason is required for a protection change (who / when is in the audit log).
    public void SetProtection(DisconnectionProtection protection, string reason, DateTimeOffset now)
    {
        if (!Enum.IsDefined(protection)) throw new ArgumentOutOfRangeException(nameof(protection));
        ProtectionReason = Required(reason, 300, nameof(reason));
        Protection = protection;
        ProtectionChangedAt = now;
    }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    private Subscriber() { }

    // The name shown on screens: "First Last" for a person, the company name for an organisation.
    public string DisplayName => Type == SubscriberType.Individual ? $"{FirstName} {LastName}" : CompanyName!;

    public static Subscriber CreateIndividual(
        string firstName, string lastName, string nationalId,
        Contact contact, Guid createdByUserId, DateTimeOffset now)
    {
        nationalId = nationalId?.Trim() ?? "";

        if (!TurkishIds.IsValidNationalId(nationalId))
        {
            throw new ArgumentException("Invalid national id.", nameof(nationalId));
        }

        var subscriber = New(SubscriberType.Individual, contact, createdByUserId, now);
        subscriber.FirstName = Required(firstName, NameMaxLength, nameof(firstName));
        subscriber.LastName = Required(lastName, NameMaxLength, nameof(lastName));
        subscriber.NationalId = nationalId;
        return subscriber;
    }

    public static Subscriber CreateCorporate(
        string companyName, string taxNumber,
        Contact contact, Guid createdByUserId, DateTimeOffset now)
    {
        taxNumber = taxNumber?.Trim() ?? "";

        if (!TurkishIds.IsValidTaxNumber(taxNumber))
        {
            throw new ArgumentException("Invalid tax number.", nameof(taxNumber));
        }

        var subscriber = New(SubscriberType.Corporate, contact, createdByUserId, now);
        subscriber.CompanyName = Required(companyName, CompanyNameMaxLength, nameof(companyName));
        subscriber.TaxNumber = taxNumber;
        return subscriber;
    }

    // The part shared by both types.
    private static Subscriber New(SubscriberType type, Contact contact, Guid createdByUserId, DateTimeOffset now)
    {
        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Creator is required.", nameof(createdByUserId));
        }

        var phone = Required(contact.Phone, PhoneMaxLength, nameof(contact.Phone));

        if (!IsPhone(phone))
        {
            throw new ArgumentException("Phone must have 10 to 13 digits.", nameof(contact.Phone));
        }

        var email = Optional(contact.Email, EmailMaxLength, nameof(contact.Email))?.ToLowerInvariant();

        // Email consent is meaningless without an email.
        if (contact.EmailConsent && email is null)
        {
            throw new ArgumentException("Email consent needs an email address.", nameof(contact.EmailConsent));
        }

        return new Subscriber
        {
            Id = Guid.CreateVersion7(),
            Type = type,
            Phone = phone,
            Email = email,
            MailingAddress = Optional(contact.MailingAddress, MailingAddressMaxLength, nameof(contact.MailingAddress)),
            SmsConsent = contact.SmsConsent,
            EmailConsent = contact.EmailConsent,
            CreatedAt = now,
            CreatedByUserId = createdByUserId
        };
    }

    // Formats like "0352 111 22 33" and "+90 532 000 00 00" are accepted: we only count the digits.
    public static bool IsPhone(string? value)
    {
        var digits = value?.Count(char.IsAsciiDigit) ?? 0;
        return digits is >= 10 and <= 13 && value!.All(c => char.IsAsciiDigit(c) || c is ' ' or '+' or '-' or '(' or ')');
    }

    private static string Required(string value, int maxLength, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
        value = value.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value.Length, maxLength, paramName);
        return value;
    }

    private static string? Optional(string? value, int maxLength, string paramName)
    {
        return string.IsNullOrWhiteSpace(value) ? null : Required(value, maxLength, paramName);
    }
}

// The subscriber's contact details (both factory methods take the same details).
public sealed record Contact(
    string Phone,
    string? Email = null,
    string? MailingAddress = null,
    bool SmsConsent = false,
    bool EmailConsent = false);
