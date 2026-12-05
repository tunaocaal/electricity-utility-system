using System.Security.Cryptography;
using Kcetas.Documents.Contracts;

namespace Kcetas.Documents.Domain;

// Document metadata. The content is in a separate table (DocumentContent) so listing does not read
// megabytes. In the MVP the content is in Postgres (included in backups, transactional); in production it
// would be an object store (S3 etc.).
public sealed class Document
{
    public const int FileNameMaxLength = 200;
    public const int MaxSizeBytes = 10 * 1024 * 1024;

    // Allowed types. The Content-Type the browser sends is not trusted: the type is detected from the content signature (magic bytes).
    public static readonly IReadOnlyList<string> AllowedContentTypes = ["image/jpeg", "image/png", "application/pdf", "text/plain"];

    private Document() { }

    public Guid Id { get; private set; }
    public DocumentOwnerType OwnerType { get; private set; }
    public Guid OwnerId { get; private set; }
    public DocumentKind Kind { get; private set; }
    public string FileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public string Sha256 { get; private set; } = null!;
    public Guid UploadedByUserId { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }

    public DocumentContent ContentRow { get; private set; } = null!;

    public static Document Create(NewDocument input, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(input.FileName);
        ArgumentNullException.ThrowIfNull(input.Content);

        if (input.OwnerId == Guid.Empty) throw new ArgumentException("Owner is required.", nameof(input));
        if (input.Content.Length == 0) throw new ArgumentException("The file is empty.", nameof(input));
        if (input.Content.Length > MaxSizeBytes) throw new ArgumentException($"A file can be at most {MaxSizeBytes / 1024 / 1024} MB.", nameof(input));

        var detected = DetectContentType(input.Content)
            ?? throw new ArgumentException("Only JPEG, PNG, PDF and plain text files are accepted.", nameof(input));

        var document = new Document
        {
            Id = Guid.CreateVersion7(),
            OwnerType = input.OwnerType,
            OwnerId = input.OwnerId,
            Kind = input.Kind,
            FileName = SafeFileName(input.FileName),
            ContentType = detected,
            SizeBytes = input.Content.Length,
            Sha256 = Convert.ToHexStringLower(SHA256.HashData(input.Content)),
            UploadedByUserId = input.UploadedByUserId,
            UploadedAt = now
        };
        document.ContentRow = new DocumentContent(document.Id, input.Content);

        return document;
    }

    // Identity documents and contracts contain personal data: only roles with personal data rights can download them.
    public bool ContainsPersonalData => Kind is DocumentKind.Contract or DocumentKind.IdentityDocument;

    public static string? DetectContentType(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return "image/jpeg";
        if (content.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return "image/png";
        if (content.StartsWith("%PDF-"u8)) return "application/pdf";

        // Plain text: valid UTF-8 and no control characters (except line breaks and tabs).
        try
        {
            var text = new System.Text.UTF8Encoding(false, throwOnInvalidBytes: true).GetString(content);
            return text.All(c => !char.IsControl(c) || c is '\n' or '\r' or '\t') ? "text/plain" : null;
        }
        catch (System.Text.DecoderFallbackException)
        {
            return null;
        }
    }

    // Paths and dangerous characters are removed (the name goes into Content-Disposition on download).
    private static string SafeFileName(string name)
    {
        var file = Path.GetFileName(name.Replace('\\', '/'));
        var clean = new string(file.Where(c => !char.IsControl(c) && c is not ('"' or '/' or '\\' or ':' or '*' or '?' or '<' or '>' or '|')).ToArray()).Trim();
        if (clean.Length == 0) clean = "document";
        return clean.Length > FileNameMaxLength ? clean[^FileNameMaxLength..] : clean;
    }
}

public sealed class DocumentContent(Guid documentId, byte[] content)
{
    public Guid DocumentId { get; private set; } = documentId;
    public byte[] Content { get; private set; } = content;
}
