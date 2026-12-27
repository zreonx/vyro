using Vyro.BuildingBlocks.Persistence;

namespace Vyro.Modules.Engagement.Domain;

public sealed class VideoReaction : Entity
{
    public Guid UserId { get; set; }
    public Guid VideoId { get; set; }
    public string Value { get; set; } = "Like"; // Like | Dislike
}

public sealed class VideoComment : Entity
{
    public Guid VideoId { get; set; }
    public Guid AuthorUserId { get; set; }
    public string AuthorUsername { get; set; } = string.Empty;
    public Guid? ParentCommentId { get; set; }
    public string Body { get; set; } = string.Empty;
    public long LikeCount { get; set; }
    public bool IsEdited { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class CommentReaction : Entity
{
    public Guid UserId { get; set; }
    public Guid CommentId { get; set; }
}

public sealed class Subscription : Entity
{
    public Guid SubscriberUserId { get; set; }
    public Guid ChannelId { get; set; }
    public bool NotificationsEnabled { get; set; } = true;
}

public sealed class Playlist : Entity
{
    public Guid OwnerUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsPrivate { get; set; } = true;
    public bool IsSystemWatchLater { get; set; }

    public ICollection<PlaylistVideo> Items { get; set; } = new List<PlaylistVideo>();
}

public sealed class PlaylistVideo : Entity
{
    public Guid PlaylistId { get; set; }
    public Playlist? Playlist { get; set; }
    public Guid VideoId { get; set; }
    public int SortOrder { get; set; }
}

public sealed class WatchHistoryEntry : Entity
{
    public Guid UserId { get; set; }
    public Guid VideoId { get; set; }
    public int PositionSeconds { get; set; }
    public int DurationSeconds { get; set; }
    public DateTimeOffset LastWatchedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class SavedVideo : Entity
{
    public Guid UserId { get; set; }
    public Guid VideoId { get; set; }
}

public sealed class Notification : Entity
{
    public Guid UserId { get; set; }
    public string Type { get; set; } = "General";
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public Guid? ReferenceId { get; set; }
    public bool IsRead { get; set; }
}
