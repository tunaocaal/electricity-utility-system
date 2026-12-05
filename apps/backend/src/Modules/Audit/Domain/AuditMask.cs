namespace Kcetas.Audit.Domain;

// What is not written to the audit log. The log is kept for a long time and is also read by roles
// without personal data rights, such as the auditor: secrets and personal data (KVKK) are masked; the
// fact that it changed stays, the value does not.
public static class AuditMask
{
    public const string Masked = "***";

    // Secrets: never.
    private static readonly HashSet<string> Secrets = ["PasswordHash", "TokenHash"];

    // Personal data (requirement 7.2).
    private static readonly HashSet<string> Personal = ["NationalId", "TaxNumber", "Phone", "Email", "MailingAddress"];

    // Never written: large content that is already stored elsewhere (outbox document, uploaded file, receipt text).
    private static readonly HashSet<string> Skipped = ["Payload", "Content"];

    public static bool IsSkipped(string property) => Skipped.Contains(property);

    public static object? Apply(string property, object? value) =>
        value is not null && (Secrets.Contains(property) || Personal.Contains(property)) ? Masked : value;
}
