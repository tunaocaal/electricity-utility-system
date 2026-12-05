namespace Kcetas.Audit.Domain;

// Audit log'a ne yazılmaz. Log uzun süre saklanır ve denetçi gibi kişisel veri yetkisi olmayan roller
// de okur: sırlar ve kişisel veriler (KVKK) maskelenir; "değişti" bilgisi kalır, değer kalmaz.
public static class AuditMask
{
    public const string Masked = "***";

    // Sırlar: asla.
    private static readonly HashSet<string> Secrets = ["PasswordHash", "TokenHash"];

    // Kişisel veri (gereksinim 7.2).
    private static readonly HashSet<string> Personal = ["NationalId", "TaxNumber", "Phone", "Email", "MailingAddress"];

    // Hiç yazılmayanlar: büyük ve zaten başka yerde duran içerik (outbox belgesi, yüklenen dosya, fiş metni).
    private static readonly HashSet<string> Skipped = ["Payload", "Content"];

    public static bool IsSkipped(string property) => Skipped.Contains(property);

    public static object? Apply(string property, object? value) =>
        value is not null && (Secrets.Contains(property) || Personal.Contains(property)) ? Masked : value;
}
