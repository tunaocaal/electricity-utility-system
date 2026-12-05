namespace Kcetas.Documents.Contracts;

// Belgenin bağlı olduğu kayıt. Her sahibi olan modül kendi türü için IDocumentOwner kaydeder.
public enum DocumentOwnerType
{
    Subscriber,
    Subscription,
    WorkOrder,
    MeterReading
}

public enum DocumentKind
{
    Contract,           // sözleşme çıktısı (ABN-REQ-05)
    IdentityDocument,   // kimlik / vekaletname vb. başvuru belgesi
    FieldReport,        // tutanak
    MeterPhoto,         // sayaç / saha fotoğrafı
    Other
}

public sealed record NewDocument(
    DocumentOwnerType OwnerType, Guid OwnerId, DocumentKind Kind,
    string FileName, string ContentType, byte[] Content, Guid UploadedByUserId);

// Diğer modüllerin belgeler hakkında yaptığı işler: sistemin ürettiği belgeyi saklamak (sözleşme çıktısı)
// ve kural kontrolü (saha iş emri fotoğrafsız tamamlanamaz).
public interface IDocuments
{
    Task<Guid> StoreAsync(NewDocument document, CancellationToken ct);

    Task<int> CountAsync(DocumentOwnerType ownerType, Guid ownerId, IReadOnlyCollection<DocumentKind> kinds, CancellationToken ct);
}

// Belge yüklenirken "böyle bir kayıt var mı?" sorusu. Documents modülü sahibi olan modülleri tanımaz:
// her modül kendi türü için bunu kaydeder (bkz. SubscriptionsModule, WorkOrdersModule, MetersModule).
public interface IDocumentOwner
{
    DocumentOwnerType Type { get; }

    Task<bool> ExistsAsync(Guid ownerId, CancellationToken ct);
}
