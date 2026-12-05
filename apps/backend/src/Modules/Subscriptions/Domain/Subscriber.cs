namespace Kcetas.Subscriptions.Domain;

// SAH-07: hassas / istisnai tüketiciler (yaşam destek cihazı, hastane, yaşlı bakım...) için kesme koruması.
public enum DisconnectionProtection
{
    None,              // normal kurallar
    ManualApproval,    // kesme iş emri açılabilir ama saha amiri onaylamadan atanamaz
    Blocked            // borçtan kesme yapılamaz
}

public enum SubscriberType
{
    Individual,  // bireysel: ad + soyad + TCKN
    Corporate    // kurumsal: unvan + VKN
}

// Abone: elektriği kullanan kişi ya da kurum. Bir abonenin birden fazla sözleşmesi
// (farklı tüketim noktalarında) olabilir; bilgisi tek yerde durur.
//
// İki türün alanları farklı olduğu için iki ayrı fabrika metodu var. Hangi alanın dolu
// olacağı türe bağlı: bireyselde CompanyName/TaxNumber hep null, kurumsalda FirstName/
// LastName/NationalId hep null. Bu kuralı sadece bu iki metot koruyor.
public sealed class Subscriber
{
    public const int NameMaxLength = 100;
    public const int CompanyNameMaxLength = 250;
    public const int PhoneMaxLength = 20;
    public const int EmailMaxLength = 256;
    public const int MailingAddressMaxLength = 500;

    public Guid Id { get; private set; }

    // Abone no: insanların kullandığı numara (5000001...). Sequence'ten, kaydedilince dolar.
    public long Number { get; private set; }

    public SubscriberType Type { get; private set; }

    public string? FirstName { get; private set; }
    public string? LastName { get; private set; }

    // TCKN: kişisel veri (KVKK). API'de yetkisi olmayana maskeli döner (bkz. AuthRoles.CanViewPersonalData).
    public string? NationalId { get; private set; }

    public string? CompanyName { get; private set; }
    public string? TaxNumber { get; private set; }

    // İletişim (gereksinim 4.1.2: zorunlu). Telefon zorunlu, e-posta isteğe bağlı.
    // Kolon null olabilir: bu kural gelmeden önce telefonsuz kaydedilmiş aboneler var.
    public string? Phone { get; private set; }
    public string? Email { get; private set; }

    // Tebligat/yazışma adresi: tüketim noktasından farklıysa (abone başka şehirde oturuyorsa).
    public string? MailingAddress { get; private set; }

    // Bildirim izinleri (KVKK / ticari ileti): SMS ve e-posta ayrı ayrı. İzin yoksa o kanaldan
    // bilgilendirme dışı ileti gönderilmez.
    public bool SmsConsent { get; private set; }
    public bool EmailConsent { get; private set; }

    // GUV-REQ-03: demo ortamında girilen kayıt, giren kişinin "sentetik veridir" onayıyla işaretlenir.
    public bool IsSynthetic { get; private set; }

    public void MarkSynthetic() => IsSynthetic = true;

    public DisconnectionProtection Protection { get; private set; }
    public string? ProtectionReason { get; private set; }
    public DateTimeOffset? ProtectionChangedAt { get; private set; }

    // Koruma değişikliğinin gerekçesi zorunlu (kim / ne zaman audit log'da).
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

    // Ekranlarda gösterilecek ad: kişi için "Ad Soyad", kurum için unvan.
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

    // İki türün ortak kısmı.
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

        // E-posta yoksa e-posta izni anlamsız.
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

    // "0352 111 22 33", "+90 532 000 00 00" gibi yazımlar kabul: sadece rakam sayısına bakıyoruz.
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

// Abonenin iletişim bilgileri (iki fabrika metodu da aynı bilgileri alır).
public sealed record Contact(
    string Phone,
    string? Email = null,
    string? MailingAddress = null,
    bool SmsConsent = false,
    bool EmailConsent = false);
