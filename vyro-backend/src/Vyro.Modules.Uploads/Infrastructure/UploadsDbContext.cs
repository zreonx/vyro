using Microsoft.EntityFrameworkCore;
using Vyro.BuildingBlocks.Persistence;
using Vyro.Modules.Uploads.Domain;

namespace Vyro.Modules.Uploads.Infrastructure;

public sealed class UploadsDbContext(DbContextOptions<UploadsDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "uploads";

    protected override string Schema => SchemaName;

    public DbSet<UploadSession> Sessions => Set<UploadSession>();
    public DbSet<UploadPart> Parts => Set<UploadPart>();
    public DbSet<VideoProcessingJob> Jobs => Set<VideoProcessingJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UploadSession>(entity =>
        {
            entity.ToTable("upload_sessions");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.FileName).HasMaxLength(255).IsRequired();
            entity.Property(s => s.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(s => s.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(s => s.OwnerUserId);
            entity.HasIndex(s => s.VideoId);
        });

        modelBuilder.Entity<UploadPart>(entity =>
        {
            entity.ToTable("upload_parts");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.StorageKey).HasMaxLength(500).IsRequired();
            entity.HasIndex(p => new { p.UploadSessionId, p.PartNumber }).IsUnique();
            entity.HasOne(p => p.UploadSession)
                .WithMany(s => s.Parts)
                .HasForeignKey(p => p.UploadSessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VideoProcessingJob>(entity =>
        {
            entity.ToTable("video_processing_jobs");
            entity.HasKey(j => j.Id);
            entity.Property(j => j.SourceObjectKey).HasMaxLength(500).IsRequired();
            entity.Property(j => j.Status).HasMaxLength(24).IsRequired();
            entity.HasIndex(j => j.VideoId);
        });
    }
}
