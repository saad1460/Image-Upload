using ImageStorage.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImageStorage.API.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ImageEntity> Images => Set<ImageEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ImageEntity>(entity =>
        {
            entity.ToTable("images");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                  .HasDefaultValueSql("uuid_generate_v4()");

            entity.Property(e => e.Tags)
                  .HasColumnType("text[]");

            entity.Property(e => e.CreatedAt)
                  .HasDefaultValueSql("NOW()");

            entity.Property(e => e.UpdatedAt)
                  .HasDefaultValueSql("NOW()");

            // Soft-delete filter: only return non-deleted images by default
            entity.HasQueryFilter(e => e.DeletedAt == null);

            // Indexes
            entity.HasIndex(e => e.UploaderId);
            entity.HasIndex(e => e.IsPublic);
            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => e.MimeType);
        });
    }
}
