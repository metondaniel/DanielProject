using DanielProject.Domain;
using Microsoft.EntityFrameworkCore;

namespace DanielProject.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Document> Documents => Set<Document>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<DocumentTag> DocumentTags => Set<DocumentTag>();
    public DbSet<DocumentShare> DocumentShares => Set<DocumentShare>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Document>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.OwnerId).IsRequired().HasMaxLength(100);
            e.Property(x => x.OwnerEmail).IsRequired().HasMaxLength(256);
            e.Property(x => x.FileName).IsRequired().HasMaxLength(260);
            e.Property(x => x.StoragePath).IsRequired().HasMaxLength(400);
            e.Property(x => x.ContentType).IsRequired().HasMaxLength(100);

            e.HasIndex(x => x.Title).HasDatabaseName("IX_Documents_Title");
            e.HasIndex(x => x.OwnerId).HasDatabaseName("IX_Documents_OwnerId");
            e.HasIndex(x => x.AccessType).HasDatabaseName("IX_Documents_AccessType");
        });

        modelBuilder.Entity<Tag>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
            e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("IX_Tags_Name");
        });

        modelBuilder.Entity<DocumentTag>(e =>
        {
            e.HasKey(x => new { x.DocumentId, x.TagId });
            e.HasOne(x => x.Document)
                .WithMany(x => x.DocumentTags)
                .HasForeignKey(x => x.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Tag)
                .WithMany(x => x.DocumentTags)
                .HasForeignKey(x => x.TagId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.TagId).HasDatabaseName("IX_DocumentTags_TagId");
        });

        modelBuilder.Entity<DocumentShare>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Document)
                .WithMany(x => x.Shares)
                .HasForeignKey(x => x.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);

            e.Property(x => x.SharedWithUserId).HasMaxLength(450);
            e.Property(x => x.SharedWithRole).HasMaxLength(450);
            e.Property(x => x.SharedWithEmail).HasMaxLength(256); 

            e.HasIndex(x => x.DocumentId).HasDatabaseName("IX_DocumentShares_DocumentId");
            e.HasIndex(x => x.SharedWithUserId).HasDatabaseName("IX_DocumentShares_SharedWithUserId");
            e.HasIndex(x => x.SharedWithRole).HasDatabaseName("IX_DocumentShares_SharedWithRole");
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.UserId).HasMaxLength(450);    
            e.Property(x => x.UserEmail).HasMaxLength(256); 
            e.Property(x => x.Action).HasMaxLength(100);    
            e.Property(x => x.IpAddress).HasMaxLength(64);
            e.Property(x => x.EntityType).HasMaxLength(100);
            e.Property(x => x.EntityId).HasMaxLength(100);
            e.Property(x => x.Details).HasMaxLength(2000);

            e.HasIndex(x => x.Timestamp).HasDatabaseName("IX_AuditLogs_Timestamp");
            e.HasIndex(x => x.UserId).HasDatabaseName("IX_AuditLogs_UserId");
        });
    }
}
