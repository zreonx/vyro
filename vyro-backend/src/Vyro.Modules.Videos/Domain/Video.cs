using Vyro.BuildingBlocks.Persistence;

namespace Vyro.Modules.Videos.Domain;

public enum VideoVisibility
{
    Public = 0,
    Unlisted = 1,
    Private = 2
}

public enum VideoStatus
{
    Uploading = 0,
    Processing = 1,
    Published = 2,
    Restricted = 3,
    Removed = 4,
    Failed = 5
}

public sealed class Video : Entity
{
    public Guid ChannelId { get; set; }
    public Guid OwnerUserId { get; set; }
    public string ChannelHandle { get; set; } = string.Empty;
    public string ChannelName { get; set; } = string.Empty;
    public string? ChannelAvatarUrl { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = "General";
    public string? TagsCsv { get; set; }
    public VideoVisibility Visibility { get; set; } = VideoVisibility.Private;
    public VideoStatus Status { get; set; } = VideoStatus.Uploading;
    public bool IsShort { get; set; }
    public bool IsDownloadable { get; set; } = true;
    public int? DurationSeconds { get; set; }
    public string? ThumbnailUrl { get; set; }
    public string? HlsManifestUrl { get; set; }
    public string? DirectMediaUrl { get; set; }
    public long ViewCount { get; set; }
    public long LikeCount { get; set; }
    public long DislikeCount { get; set; }
    public long CommentCount { get; set; }
    public DateTimeOffset? PublishedAtUtc { get; set; }
    public bool IsDeleted { get; set; }

    public ICollection<VideoVariant> Variants { get; set; } = new List<VideoVariant>();
}

public sealed class VideoVariant : Entity
{
    public Guid VideoId { get; set; }
    public Video? Video { get; set; }
    public string Resolution { get; set; } = string.Empty;
    public int BitrateKbps { get; set; }
    public string ManifestUrl { get; set; } = string.Empty;
}

public sealed class VideoView : Entity
{
    public Guid VideoId { get; set; }
    public Guid? ViewerUserId { get; set; }
}
