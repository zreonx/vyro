using Microsoft.EntityFrameworkCore;
using Vyro.BuildingBlocks.Abstractions;
using Vyro.BuildingBlocks.Abstractions.Contracts;
using Vyro.Modules.Videos.Domain;
using Vyro.Modules.Videos.Infrastructure;

namespace Vyro.Modules.Videos.Application;

public sealed record VideoVariantDto(string Resolution, int BitrateKbps, string ManifestUrl);

public sealed record VideoCardDto(
    Guid Id,
    Guid ChannelId,
    string ChannelHandle,
    string ChannelName,
    string? ChannelAvatarUrl,
    string Title,
    string Category,
    bool IsShort,
    bool IsDownloadable,
    int? DurationSeconds,
    string? ThumbnailUrl,
    string? StreamUrl,
    string? HlsManifestUrl,
    long ViewCount,
    long LikeCount,
    long CommentCount,
    DateTimeOffset? PublishedAtUtc);

public sealed record VideoDetailDto(
    Guid Id,
    Guid ChannelId,
    Guid OwnerUserId,
    string ChannelHandle,
    string ChannelName,
    string? ChannelAvatarUrl,
    string Title,
    string? Description,
    string Category,
    IReadOnlyList<string> Tags,
    string Visibility,
    string Status,
    bool IsShort,
    bool IsDownloadable,
    int? DurationSeconds,
    string? ThumbnailUrl,
    string? HlsManifestUrl,
    string? DirectMediaUrl,
    string? StreamUrl,
    long ViewCount,
    long LikeCount,
    long DislikeCount,
    long CommentCount,
    DateTimeOffset? PublishedAtUtc,
    IReadOnlyList<VideoVariantDto> Variants);

public sealed record UpdateVideoRequest(
    string? Title,
    string? Description,
    string? Category,
    string? Visibility,
    bool? IsDownloadable,
    string? TagsCsv);

public sealed record TrendingResponseDto(
    string RankingRule,
    IReadOnlyList<VideoCardDto> Items);

public sealed record SearchResponseDto(
    string Query,
    IReadOnlyList<VideoCardDto> Videos,
    IReadOnlyList<ChannelSummaryContract> Channels,
    string? NextCursor,
    bool HasMore);

public sealed class VideosService(
    VideosDbContext db,
    IChannelLookup channelLookup,
    IClock clock) : IVideoLookup
{
    public static readonly string[] DefaultCategories =
        ["All", "General", "Music", "Tech", "Design", "Gaming", "Education", "Science", "Travel", "Sports"];

    public const string TrendingRankingRule =
        "score = (views + 3*likes + 5*comments) / pow(ageHours + 2.0, 1.5)";

    public async Task<PagedResponse<VideoCardDto>> ListFeedAsync(
        string? category,
        Guid? channelId,
        bool? isShort,
        string? cursor,
        int pageSize,
        CancellationToken ct)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = db.Videos.AsNoTracking()
            .Where(v => v.Status == VideoStatus.Published && v.Visibility == VideoVisibility.Public);

        if (!string.IsNullOrWhiteSpace(category) && !category.Equals("All", StringComparison.OrdinalIgnoreCase))
            query = query.Where(v => v.Category == category.Trim());

        if (channelId.HasValue)
            query = query.Where(v => v.ChannelId == channelId.Value);

        if (isShort.HasValue)
            query = query.Where(v => v.IsShort == isShort.Value);

        if (TryDecodeCursor(cursor, out var cursorDate, out var cursorId))
        {
            query = query.Where(v =>
                v.PublishedAtUtc < cursorDate ||
                (v.PublishedAtUtc == cursorDate && v.Id.CompareTo(cursorId) < 0));
        }

        var rows = await query
            .OrderByDescending(v => v.PublishedAtUtc)
            .ThenByDescending(v => v.Id)
            .Take(pageSize + 1)
            .ToListAsync(ct);

        var hasMore = rows.Count > pageSize;
        var page = hasMore ? rows.Take(pageSize).ToList() : rows;
        var nextCursor = hasMore && page.Count > 0 && page[^1].PublishedAtUtc.HasValue
            ? EncodeCursor(page[^1].PublishedAtUtc!.Value, page[^1].Id)
            : null;

        return new PagedResponse<VideoCardDto>(page.Select(ToCard).ToList(), nextCursor, hasMore, pageSize);
    }

    public async Task<Result<VideoDetailDto>> GetDetailAsync(Guid videoId, Guid? actorUserId, bool isModerator, CancellationToken ct)
    {
        var video = await db.Videos.AsNoTracking()
            .Include(v => v.Variants)
            .FirstOrDefaultAsync(v => v.Id == videoId, ct);

        if (video is null)
            return Result.Failure<VideoDetailDto>(Error.NotFound("video.not_found", "Video not found."));

        var isOwner = actorUserId.HasValue && actorUserId.Value == video.OwnerUserId;

        if (video.Status is VideoStatus.Removed or VideoStatus.Restricted && !isOwner && !isModerator)
            return Result.Failure<VideoDetailDto>(Error.Forbidden("video.restricted", "This video is not available."));

        if (video.Visibility == VideoVisibility.Private && !isOwner && !isModerator)
            return Result.Failure<VideoDetailDto>(Error.Forbidden("video.private", "You do not have access to this private video."));

        if (video.Status is VideoStatus.Uploading or VideoStatus.Processing or VideoStatus.Failed && !isOwner && !isModerator)
            return Result.Failure<VideoDetailDto>(Error.Forbidden("video.unavailable", "This video is not ready for playback."));

        return Result.Success(ToDetail(video));
    }

    public async Task<Result<VideoDetailDto>> UpdateAsync(Guid videoId, Guid actorUserId, UpdateVideoRequest req, CancellationToken ct)
    {
        var video = await db.Videos.Include(v => v.Variants).FirstOrDefaultAsync(v => v.Id == videoId, ct);
        if (video is null)
            return Result.Failure<VideoDetailDto>(Error.NotFound("video.not_found", "Video not found."));
        if (video.OwnerUserId != actorUserId)
            return Result.Failure<VideoDetailDto>(Error.Forbidden("video.forbidden", "You do not own this video."));

        if (req.Title is not null)
        {
            var t = req.Title.Trim();
            if (t.Length is < 2 or > 160)
                return Result.Failure<VideoDetailDto>(Error.Validation("video.invalid_title", "Title must be 2-160 characters."));
            video.Title = t;
        }
        if (req.Description is not null) video.Description = req.Description.Trim();
        if (req.Category is not null && !string.IsNullOrWhiteSpace(req.Category)) video.Category = req.Category.Trim();
        if (req.TagsCsv is not null) video.TagsCsv = req.TagsCsv.Trim();
        if (req.IsDownloadable.HasValue) video.IsDownloadable = req.IsDownloadable.Value;
        if (req.Visibility is not null && Enum.TryParse<VideoVisibility>(req.Visibility, ignoreCase: true, out var vis))
            video.Visibility = vis;

        await db.SaveChangesAsync(ct);
        return Result.Success(ToDetail(video));
    }

    public async Task<Result> DeleteAsync(Guid videoId, Guid actorUserId, bool isModerator, CancellationToken ct)
    {
        var video = await db.Videos.FirstOrDefaultAsync(v => v.Id == videoId, ct);
        if (video is null)
            return Result.Failure(Error.NotFound("video.not_found", "Video not found."));
        if (video.OwnerUserId != actorUserId && !isModerator)
            return Result.Failure(Error.Forbidden("video.forbidden", "You do not own this video."));

        video.IsDeleted = true;
        video.Status = VideoStatus.Removed;
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<long>> RecordViewAsync(Guid videoId, Guid? viewerUserId, CancellationToken ct)
    {
        var video = await db.Videos.FirstOrDefaultAsync(v => v.Id == videoId, ct);
        if (video is null)
            return Result.Failure<long>(Error.NotFound("video.not_found", "Video not found."));

        video.ViewCount += 1;
        db.Views.Add(new VideoView { VideoId = videoId, ViewerUserId = viewerUserId });
        await db.SaveChangesAsync(ct);
        return Result.Success(video.ViewCount);
    }

    public async Task<IReadOnlyList<VideoCardDto>> GetRelatedAsync(Guid videoId, int limit, CancellationToken ct)
    {
        limit = Math.Clamp(limit, 1, 25);
        var source = await db.Videos.AsNoTracking().FirstOrDefaultAsync(v => v.Id == videoId, ct);
        var category = source?.Category;

        var rows = await db.Videos.AsNoTracking()
            .Where(v => v.Id != videoId && v.Status == VideoStatus.Published && v.Visibility == VideoVisibility.Public)
            .OrderByDescending(v => category != null && v.Category == category)
            .ThenByDescending(v => v.ViewCount)
            .ThenByDescending(v => v.PublishedAtUtc)
            .Take(limit)
            .ToListAsync(ct);

        return rows.Select(ToCard).ToList();
    }

    public async Task<TrendingResponseDto> GetTrendingAsync(string? category, int limit, CancellationToken ct)
    {
        limit = Math.Clamp(limit, 1, 50);
        var query = db.Videos.AsNoTracking()
            .Where(v => v.Status == VideoStatus.Published && v.Visibility == VideoVisibility.Public && !v.IsShort);

        if (!string.IsNullOrWhiteSpace(category) && !category.Equals("All", StringComparison.OrdinalIgnoreCase))
            query = query.Where(v => v.Category == category.Trim());

        var candidates = await query.Take(200).ToListAsync(ct);
        var now = clock.UtcNow;

        var ranked = candidates
            .OrderByDescending(v =>
            {
                var ageHours = Math.Max(0.0, (now - (v.PublishedAtUtc ?? v.CreatedAtUtc)).TotalHours);
                return (v.ViewCount + (3.0 * v.LikeCount) + (5.0 * v.CommentCount)) / Math.Pow(ageHours + 2.0, 1.5);
            })
            .Take(limit)
            .Select(ToCard)
            .ToList();

        return new TrendingResponseDto(TrendingRankingRule, ranked);
    }

    public async Task<SearchResponseDto> SearchAsync(string? q, string? type, string? category, string? sort, int pageSize, CancellationToken ct)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);
        var term = q?.Trim() ?? string.Empty;
        var normType = type?.Trim().ToLowerInvariant() ?? "all";

        var videos = new List<VideoCardDto>();
        if (normType is "all" or "videos")
        {
            var vQuery = db.Videos.AsNoTracking()
                .Where(v => v.Status == VideoStatus.Published && v.Visibility == VideoVisibility.Public);

            if (!string.IsNullOrWhiteSpace(term))
            {
                var upper = term.ToUpperInvariant();
                vQuery = vQuery.Where(v =>
                    v.Title.ToUpper().Contains(upper) ||
                    (v.Description != null && v.Description.ToUpper().Contains(upper)) ||
                    (v.TagsCsv != null && v.TagsCsv.ToUpper().Contains(upper)));
            }

            if (!string.IsNullOrWhiteSpace(category) && !category.Equals("All", StringComparison.OrdinalIgnoreCase))
                vQuery = vQuery.Where(v => v.Category == category.Trim());

            vQuery = sort?.ToLowerInvariant() switch
            {
                "views" => vQuery.OrderByDescending(v => v.ViewCount),
                "likes" => vQuery.OrderByDescending(v => v.LikeCount),
                _ => vQuery.OrderByDescending(v => v.PublishedAtUtc)
            };

            var rows = await vQuery.Take(pageSize).ToListAsync(ct);
            videos = rows.Select(ToCard).ToList();
        }

        IReadOnlyList<ChannelSummaryContract> channels = [];
        if (normType is "all" or "channels" && !string.IsNullOrWhiteSpace(term))
        {
            channels = await channelLookup.SearchChannelsAsync(term, 10, ct);
        }

        return new SearchResponseDto(term, videos, channels, null, false);
    }

    public async Task<IReadOnlyList<string>> SuggestAsync(string? q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q)) return [];
        var upper = q.Trim().ToUpperInvariant();
        return await db.Videos.AsNoTracking()
            .Where(v => v.Status == VideoStatus.Published && v.Visibility == VideoVisibility.Public && v.Title.ToUpper().Contains(upper))
            .OrderByDescending(v => v.ViewCount)
            .Select(v => v.Title)
            .Distinct()
            .Take(8)
            .ToListAsync(ct);
    }

    // IVideoLookup cross-module contract implementation
    public async Task<VideoSummaryContract?> GetVideoSummaryAsync(Guid videoId, CancellationToken ct = default)
    {
        return await db.Videos.AsNoTracking()
            .Where(v => v.Id == videoId)
            .Select(v => ToContract(v))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<VideoSummaryContract>> GetVideosByIdsAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken ct = default)
    {
        if (videoIds.Count == 0) return [];
        var rows = await db.Videos.AsNoTracking()
            .Where(v => videoIds.Contains(v.Id))
            .ToListAsync(ct);
        return rows.Select(ToContract).ToList();
    }

    public async Task<IReadOnlyList<VideoSummaryContract>> GetPublishedByChannelIdsAsync(IReadOnlyCollection<Guid> channelIds, int limit, CancellationToken ct = default)
    {
        if (channelIds.Count == 0) return [];
        var rows = await db.Videos.AsNoTracking()
            .Where(v => channelIds.Contains(v.ChannelId) && v.Status == VideoStatus.Published && v.Visibility == VideoVisibility.Public)
            .OrderByDescending(v => v.PublishedAtUtc)
            .Take(limit)
            .ToListAsync(ct);
        return rows.Select(ToContract).ToList();
    }

    public async Task<Guid> EnsureDraftVideoAsync(CreateDraftVideoRequest req, CancellationToken ct = default)
    {
        var visibility = Enum.TryParse<VideoVisibility>(req.Visibility, ignoreCase: true, out var v)
            ? v : VideoVisibility.Private;

        var video = new Video
        {
            ChannelId = req.ChannelId,
            OwnerUserId = req.OwnerUserId,
            ChannelHandle = req.ChannelHandle,
            ChannelName = req.ChannelName,
            ChannelAvatarUrl = req.ChannelAvatarUrl,
            Title = req.Title.Trim(),
            Description = req.Description?.Trim(),
            Category = string.IsNullOrWhiteSpace(req.Category) ? "General" : req.Category.Trim(),
            Visibility = visibility,
            Status = VideoStatus.Uploading,
            IsShort = req.IsShort,
            IsDownloadable = req.IsDownloadable
        };

        db.Videos.Add(video);
        await db.SaveChangesAsync(ct);
        return video.Id;
    }

    public async Task MarkVideoReadyAsync(
        Guid videoId,
        int? durationSeconds,
        string? thumbnailUrl,
        string? hlsManifestUrl,
        string? directMediaUrl,
        IReadOnlyList<VideoVariantContract> variants,
        CancellationToken ct = default)
    {
        var video = await db.Videos.Include(v => v.Variants).FirstOrDefaultAsync(v => v.Id == videoId, ct);
        if (video is null) return;

        video.DurationSeconds = durationSeconds;
        video.ThumbnailUrl = thumbnailUrl;
        video.HlsManifestUrl = hlsManifestUrl;
        video.DirectMediaUrl = directMediaUrl;
        video.Status = VideoStatus.Published;
        video.PublishedAtUtc ??= clock.UtcNow;

        foreach (var variant in variants)
        {
            video.Variants.Add(new VideoVariant
            {
                VideoId = video.Id,
                Resolution = variant.Resolution,
                BitrateKbps = variant.BitrateKbps,
                ManifestUrl = variant.ManifestUrl
            });
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task MarkVideoFailedAsync(Guid videoId, CancellationToken ct = default)
    {
        var video = await db.Videos.FirstOrDefaultAsync(v => v.Id == videoId, ct);
        if (video is null) return;
        video.Status = VideoStatus.Failed;
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateVideoStatsAsync(Guid videoId, int? likeDelta = null, int? dislikeDelta = null, int? commentDelta = null, CancellationToken ct = default)
    {
        var video = await db.Videos.FirstOrDefaultAsync(v => v.Id == videoId, ct);
        if (video is null) return;
        if (likeDelta.HasValue) video.LikeCount = Math.Max(0, video.LikeCount + likeDelta.Value);
        if (dislikeDelta.HasValue) video.DislikeCount = Math.Max(0, video.DislikeCount + dislikeDelta.Value);
        if (commentDelta.HasValue) video.CommentCount = Math.Max(0, video.CommentCount + commentDelta.Value);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> ApplyVideoModerationAsync(Guid videoId, string targetStatus, CancellationToken ct = default)
    {
        var video = await db.Videos.FirstOrDefaultAsync(v => v.Id == videoId, ct);
        if (video is null) return false;
        if (!Enum.TryParse<VideoStatus>(targetStatus, ignoreCase: true, out var status)) return false;
        video.Status = status;
        if (status == VideoStatus.Removed) video.IsDeleted = true;
        await db.SaveChangesAsync(ct);
        return true;
    }

    private static VideoCardDto ToCard(Video v) => new(
        v.Id, v.ChannelId, v.ChannelHandle, v.ChannelName, v.ChannelAvatarUrl,
        v.Title, v.Category, v.IsShort, v.IsDownloadable, v.DurationSeconds,
        v.ThumbnailUrl, v.HlsManifestUrl ?? v.DirectMediaUrl, v.HlsManifestUrl,
        v.ViewCount, v.LikeCount, v.CommentCount, v.PublishedAtUtc);

    private static VideoDetailDto ToDetail(Video v) => new(
        v.Id, v.ChannelId, v.OwnerUserId, v.ChannelHandle, v.ChannelName, v.ChannelAvatarUrl,
        v.Title, v.Description, v.Category,
        string.IsNullOrWhiteSpace(v.TagsCsv) ? [] : v.TagsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        v.Visibility.ToString(), v.Status.ToString(), v.IsShort, v.IsDownloadable, v.DurationSeconds,
        v.ThumbnailUrl, v.HlsManifestUrl, v.DirectMediaUrl, v.HlsManifestUrl ?? v.DirectMediaUrl,
        v.ViewCount, v.LikeCount, v.DislikeCount, v.CommentCount, v.PublishedAtUtc,
        v.Variants.Select(x => new VideoVariantDto(x.Resolution, x.BitrateKbps, x.ManifestUrl)).ToList());

    private static VideoSummaryContract ToContract(Video v) => new(
        v.Id, v.ChannelId, v.OwnerUserId, v.ChannelHandle, v.ChannelName, v.ChannelAvatarUrl,
        v.Title, v.ThumbnailUrl, v.HlsManifestUrl, v.DirectMediaUrl, v.DurationSeconds,
        v.Visibility.ToString(), v.Status.ToString(), v.Category, v.IsShort, v.IsDownloadable,
        v.ViewCount, v.LikeCount, v.DislikeCount, v.CommentCount, v.PublishedAtUtc);

    private static string EncodeCursor(DateTimeOffset date, Guid id) =>
        Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{date.UtcDateTime.Ticks}|{id:N}"));

    private static bool TryDecodeCursor(string? cursor, out DateTimeOffset date, out Guid id)
    {
        date = default;
        id = default;
        if (string.IsNullOrWhiteSpace(cursor)) return false;
        try
        {
            var raw = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(cursor));
            var parts = raw.Split('|');
            if (parts.Length != 2) return false;
            date = new DateTimeOffset(long.Parse(parts[0]), TimeSpan.Zero);
            id = Guid.ParseExact(parts[1], "N");
            return true;
        }
        catch
        {
            return false;
        }
    }
}
