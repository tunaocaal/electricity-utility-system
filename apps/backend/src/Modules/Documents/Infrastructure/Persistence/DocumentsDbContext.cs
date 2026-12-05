using Kcetas.Documents.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Documents.Infrastructure.Persistence;

public class DocumentsDbContext(DbContextOptions<DocumentsDbContext> options) : DbContext(options)
{
    public const string Schema = "documents";

    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentContent> Contents => Set<DocumentContent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Document>(entity =>
        {
            entity.ToTable("documents");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.OwnerType).HasColumnName("owner_type").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.OwnerId).HasColumnName("owner_id");
            entity.Property(x => x.Kind).HasColumnName("kind").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(Document.FileNameMaxLength);
            entity.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(50);
            entity.Property(x => x.SizeBytes).HasColumnName("size_bytes");
            entity.Property(x => x.Sha256).HasColumnName("sha256").HasMaxLength(64).IsFixedLength();
            entity.Property(x => x.UploadedByUserId).HasColumnName("uploaded_by_user_id");
            entity.Property(x => x.UploadedAt).HasColumnName("uploaded_at");

            entity.HasIndex(x => new { x.OwnerType, x.OwnerId });

            entity.HasOne(x => x.ContentRow).WithOne().HasForeignKey<DocumentContent>(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DocumentContent>(entity =>
        {
            entity.ToTable("document_contents");
            entity.HasKey(x => x.DocumentId);

            entity.Property(x => x.DocumentId).HasColumnName("document_id").ValueGeneratedNever();
            entity.Property(x => x.Content).HasColumnName("content");
        });
    }
}
