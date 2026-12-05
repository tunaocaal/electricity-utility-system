namespace Kcetas.Documents.Contracts;

// The record a document belongs to. Every owning module registers an IDocumentOwner for its own type.
public enum DocumentOwnerType
{
    Subscriber,
    Subscription,
    WorkOrder,
    MeterReading
}

public enum DocumentKind
{
    Contract,           // contract document (ABN-REQ-05)
    IdentityDocument,   // identity document / power of attorney and other application documents
    FieldReport,        // tutanak
    MeterPhoto,         // meter / field photo
    Other
}

public sealed record NewDocument(
    DocumentOwnerType OwnerType, Guid OwnerId, DocumentKind Kind,
    string FileName, string ContentType, byte[] Content, Guid UploadedByUserId);

// What other modules do with documents: store a system-generated document (contract document) and check
// rules (a field work order cannot be completed without a photo).
public interface IDocuments
{
    Task<Guid> StoreAsync(NewDocument document, CancellationToken ct);

    Task<int> CountAsync(DocumentOwnerType ownerType, Guid ownerId, IReadOnlyCollection<DocumentKind> kinds, CancellationToken ct);
}

// The "does this record exist?" question when uploading a document. The Documents module does not
// know the owning modules: each module registers this for its own type (see SubscriptionsModule,
// WorkOrdersModule, MetersModule).
public interface IDocumentOwner
{
    DocumentOwnerType Type { get; }

    Task<bool> ExistsAsync(Guid ownerId, CancellationToken ct);
}
