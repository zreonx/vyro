using Microsoft.EntityFrameworkCore;
using Vyro.BuildingBlocks.Persistence;
using Vyro.Modules.Videos.Domain;

namespace Vyro.Modules.Videos.Infrastructure;

public sealed class VideosDbContext(DbContextOptions<VideosDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "videos";

    protected override string Schema => SchemaName;

    public DbSet<Video> Videos => Set<Video>();
    public DbSet<VideoVariant> Variants => Set<VideoVariant>();
    public DbSet<VideoView> Views => Set<VideoView>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Video>(entity =>
        {
            entity.ToTable("videos");
            entity.HasKey(v => v.Id);

            entity.Property(v => v.Title).HasMaxLength(160).IsRequired();
            entity.Property(v => v.Description).HasMaxLength(5000);
            entity.Property(v => v.ChannelHandle).HasMaxLength(60);
            entity.Property(v => v.ChannelName).HasMaxLength(100);
            entity.Property(v => v.Category).HasMaxLength(50).IsRequired();
            entity.Property(v => v.TagsCsv).HasMaxLength(500);
            entity.Property(v => v.ThumbnailUrl).HasMaxLength(500);
            entity.Property(v => v.HlsManifestUrl).HasMaxLength(500);
            entity.Property(v => v.DirectMediaUrl).HasMaxLength(500);
            entity.Property(v => v.Visibility).HasConversion<string>().HasMaxLength(20);
            entity.Property(v => v.Status).HasConversion<string>().HasMaxLength(20);

            entity.HasIndex(v => new { v.Status, v.Visibility, v.PublishedAtUtc, v.Id });
            entity.HasIndex(v => v.ChannelId);
            entity.HasIndex(v => v.Category);
            entity.HasIndex(v => v.IsShort);
            entity.HasQueryFilter(v => !v.IsDeleted);
        });

        modelBuilder.Entity<VideoVariant>(entity =>
        {
            entity.ToTable("video_variants");
            entity.HasKey(v => v.Id);
            entity.Property(v => v.Resolution).HasMaxLength(20).IsRequired();
            entity.Property(v => v.ManifestUrl).HasMaxLength(500).IsRequired();
            entity.HasOne(v => v.Video)
                .WithMany(p => p.Variants)
                .HasForeignKey(v => v.VideoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VideoView>(entity =>
        {
            entity.ToTable("video_views");
            entity.HasKey(v => v.Id);
            entity.HasIndex(v => v.VideoId);
        });
    }
}
