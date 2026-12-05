namespace Kcetas.Subscriptions.Domain;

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

    public Guid Id { get; private set; }
    public SubscriberType Type { get; private set; }

    public string? FirstName { get; private set; }
    public string? LastName { get; private set; }

    // TCKN: kişisel veri (KVKK). Sadece giriş yapmış personel görebilir.
    public string? NationalId { get; private set; }

    public string? CompanyName { get; private set; }
    public string? TaxNumber { get; private set; }

    public string? Phone { get; private set; }
    public string? Email { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    private Subscriber() { }

    // Ekranlarda gösterilecek ad: kişi için "Ad Soyad", kurum için unvan.
    public string DisplayName => Type == SubscriberType.Individual ? $"{FirstName} {LastName}" : CompanyName!;

    public static Subscriber CreateIndividual(
        string firstName, string lastName, string nationalId,
        string? phone, string? email, Guid createdByUserId, DateTimeOffset now)
    {
        nationalId = nationalId?.Trim() ?? "";

        if (!TurkishIds.IsValidNationalId(nationalId))
        {
            throw new ArgumentException("Invalid national id.", nameof(nationalId));
        }

        var subscriber = New(SubscriberType.Individual, phone, email, createdByUserId, now);
        subscriber.FirstName = Required(firstName, NameMaxLength, nameof(firstName));
        subscriber.LastName = Required(lastName, NameMaxLength, nameof(lastName));
        subscriber.NationalId = nationalId;
        return subscriber;
    }

    public static Subscriber CreateCorporate(
        string companyName, string taxNumber,
        string? phone, string? email, Guid createdByUserId, DateTimeOffset now)
    {
        taxNumber = taxNumber?.Trim() ?? "";

        if (!TurkishIds.IsValidTaxNumber(taxNumber))
        {
            throw new ArgumentException("Invalid tax number.", nameof(taxNumber));
        }

        var subscriber = New(SubscriberType.Corporate, phone, email, createdByUserId, now);
        subscriber.CompanyName = Required(companyName, CompanyNameMaxLength, nameof(companyName));
        subscriber.TaxNumber = taxNumber;
        return subscriber;
    }

    // İki türün ortak kısmı.
    private static Subscriber New(SubscriberType type, string? phone, string? email, Guid createdByUserId, DateTimeOffset now)
    {
        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Creator is required.", nameof(createdByUserId));
        }

        return new Subscriber
        {
            Id = Guid.CreateVersion7(),
            Type = type,
            Phone = Optional(phone, PhoneMaxLength, nameof(phone)),
            Email = Optional(email, EmailMaxLength, nameof(email))?.ToLowerInvariant(),
            CreatedAt = now,
            CreatedByUserId = createdByUserId
        };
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
