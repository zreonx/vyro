namespace Vyro.BuildingBlocks.Abstractions.Contracts;

public sealed record ChannelSummaryContract(
    Guid Id,
    Guid OwnerUserId,
    string Handle,
    string Name,
    string? AvatarUrl,
    long SubscriberCount);

public interface IChannelLookup
{
    Task<ChannelSummaryContract?> GetChannelSummaryAsync(Guid channelId, CancellationToken ct = default);
    Task<ChannelSummaryContract?> GetChannelByHandleAsync(string handle, CancellationToken ct = default);
    Task<bool> IsChannelOwnerAsync(Guid channelId, Guid userId, CancellationToken ct = default);
    Task AdjustSubscriberCountAsync(Guid channelId, int delta, CancellationToken ct = default);
    Task<IReadOnlyList<ChannelSummaryContract>> SearchChannelsAsync(string query, int limit, CancellationToken ct = default);
}

public sealed record VideoSummaryContract(
    Guid Id,
    Guid ChannelId,
    Guid OwnerUserId,
    string ChannelHandle,
    string ChannelName,
    string? ChannelAvatarUrl,
    string Title,
    string? ThumbnailUrl,
    string? HlsManifestUrl,
    string? DirectMediaUrl,
    int? DurationSeconds,
    string Visibility,
    string Status,
    string Category,
    bool IsShort,
    bool IsDownloadable,
    long ViewCount,
    long LikeCount,
    long DislikeCount,
    long CommentCount,
    DateTimeOffset? PublishedAtUtc);

public sealed record CreateDraftVideoRequest(
    Guid ChannelId,
    Guid OwnerUserId,
    string ChannelHandle,
    string ChannelName,
    string? ChannelAvatarUrl,
    string Title,
    string? Description,
    string Category,
    string Visibility,
    bool IsShort,
    bool IsDownloadable);

public sealed record VideoVariantContract(
    string Resolution,
    int BitrateKbps,
    string ManifestUrl);

public interface IVideoLookup
{
    Task<VideoSummaryContract?> GetVideoSummaryAsync(Guid videoId, CancellationToken ct = default);
    Task<IReadOnlyList<VideoSummaryContract>> GetVideosByIdsAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken ct = default);
    Task<IReadOnlyList<VideoSummaryContract>> GetPublishedByChannelIdsAsync(IReadOnlyCollection<Guid> channelIds, int limit, CancellationToken ct = default);
    Task<Guid> EnsureDraftVideoAsync(CreateDraftVideoRequest request, CancellationToken ct = default);
    Task MarkVideoReadyAsync(
        Guid videoId,
        int? durationSeconds,
        string? thumbnailUrl,
        string? hlsManifestUrl,
        string? directMediaUrl,
        IReadOnlyList<VideoVariantContract> variants,
        CancellationToken ct = default);
    Task MarkVideoFailedAsync(Guid videoId, CancellationToken ct = default);
    Task UpdateVideoStatsAsync(Guid videoId, int? likeDelta = null, int? dislikeDelta = null, int? commentDelta = null, CancellationToken ct = default);
    Task<bool> ApplyVideoModerationAsync(Guid videoId, string targetStatus, CancellationToken ct = default);
}

public interface INotificationWriter
{
    Task CreateNotificationAsync(
        Guid userId,
        string type,
        string title,
        string body,
        Guid? referenceId = null,
        CancellationToken ct = default);
}

public sealed class MediaStorageOptions
{
    public const string SectionName = "MediaStorage";
    public string Mode { get; init; } = "Local";
    public string RootPath { get; init; } = "media-storage";
    public string PublicBasePath { get; init; } = "/media";
}

public interface IMediaStorage
{
    string GetStorageRoot();
    string GetPublicUrl(string relativePath);
    Task<string> SavePartAsync(Guid sessionId, int partNumber, Stream content, CancellationToken ct = default);
    Task<string> AssemblePartsAsync(Guid sessionId, string targetFileName, IReadOnlyList<int> orderedPartNumbers, CancellationToken ct = default);
    Task<string> SaveProcessedFileAsync(string relativePath, Stream content, CancellationToken ct = default);
    Task<Stream?> OpenReadAsync(string relativePath, CancellationToken ct = default);
    Task DeletePrefixAsync(string relativePrefix, CancellationToken ct = default);
}
