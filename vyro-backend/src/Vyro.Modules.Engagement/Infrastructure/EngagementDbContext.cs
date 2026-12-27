using Microsoft.EntityFrameworkCore;
using Vyro.BuildingBlocks.Persistence;
using Vyro.Modules.Engagement.Domain;

namespace Vyro.Modules.Engagement.Infrastructure;

public sealed class EngagementDbContext(DbContextOptions<EngagementDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "engagement";

    protected override string Schema => SchemaName;

    public DbSet<VideoReaction> VideoReactions => Set<VideoReaction>();
    public DbSet<VideoComment> Comments => Set<VideoComment>();
    public DbSet<CommentReaction> CommentReactions => Set<CommentReaction>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Playlist> Playlists => Set<Playlist>();
    public DbSet<PlaylistVideo> PlaylistVideos => Set<PlaylistVideo>();
    public DbSet<WatchHistoryEntry> WatchHistory => Set<WatchHistoryEntry>();
    public DbSet<SavedVideo> SavedVideos => Set<SavedVideo>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<VideoReaction>(e =>
        {
            e.ToTable("video_reactions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Value).HasMaxLength(16).IsRequired();
            e.HasIndex(x => new { x.UserId, x.VideoId }).IsUnique();
        });

        modelBuilder.Entity<VideoComment>(e =>
        {
            e.ToTable("video_comments");
            e.HasKey(x => x.Id);
            e.Property(x => x.AuthorUsername).HasMaxLength(60).IsRequired();
            e.Property(x => x.Body).HasMaxLength(2000).IsRequired();
            e.HasIndex(x => new { x.VideoId, x.ParentCommentId, x.CreatedAtUtc });
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        modelBuilder.Entity<CommentReaction>(e =>
        {
            e.ToTable("comment_reactions");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.UserId, x.CommentId }).IsUnique();
        });

        modelBuilder.Entity<Subscription>(e =>
        {
            e.ToTable("subscriptions");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.SubscriberUserId, x.ChannelId }).IsUnique();
        });

        modelBuilder.Entity<Playlist>(e =>
        {
            e.ToTable("playlists");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(120).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000);
            e.HasIndex(x => x.OwnerUserId);
        });

        modelBuilder.Entity<PlaylistVideo>(e =>
        {
            e.ToTable("playlist_videos");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.PlaylistId, x.VideoId }).IsUnique();
            e.HasOne(x => x.Playlist)
                .WithMany(p => p.Items)
                .HasForeignKey(x => x.PlaylistId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WatchHistoryEntry>(e =>
        {
            e.ToTable("watch_history");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.UserId, x.VideoId }).IsUnique();
        });

        modelBuilder.Entity<SavedVideo>(e =>
        {
            e.ToTable("saved_videos");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.UserId, x.VideoId }).IsUnique();
        });

        modelBuilder.Entity<Notification>(e =>
        {
            e.ToTable("notifications");
            e.HasKey(x => x.Id);
            e.Property(x => x.Type).HasMaxLength(40).IsRequired();
            e.Property(x => x.Title).HasMaxLength(160).IsRequired();
            e.Property(x => x.Body).HasMaxLength(500).IsRequired();
            e.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAtUtc });
        });
    }
}
