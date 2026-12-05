using Kcetas.Auth.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Auth.Infrastructure.Persistence;

public class AuthDbContext(DbContextOptions<AuthDbContext> options) : DbContext(options)
{
    public const string Schema = "auth";

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");

            entity.HasKey(x => x.Id);

            // Guid'i biz üretiyoruz (User.Create), veritabanı değil.
            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(User.EmailMaxLength).IsRequired();
            entity.Property(x => x.PasswordHash).HasColumnName("password_hash").IsRequired();
            // Enum sayı (0, 1) olarak değil adıyla ("Admin", "Staff") saklansın: tabloya bakınca okunur,
            // enum'a yeni değer eklenince sıra kayması eski kayıtları bozmaz.
            entity.Property(x => x.Role).HasColumnName("role").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");

            // Aynı e-postayla iki kullanıcı olamaz.
            entity.HasIndex(x => x.Email).IsUnique();
        });
    }
}
