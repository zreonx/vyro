using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Vyro.BuildingBlocks.Abstractions;
using Vyro.BuildingBlocks.Abstractions.Contracts;
using Vyro.BuildingBlocks.Persistence;
using Vyro.BuildingBlocks.Security;
using Vyro.Modules.Engagement.Domain;
using Vyro.Modules.Engagement.Infrastructure;

namespace Vyro.Modules.Engagement;

public sealed record SetReactionRequest(string Value);
public sealed record CreateCommentRequest(Guid VideoId, string Body, Guid? ParentCommentId = null);
public sealed record UpdateCommentRequest(string Body);
public sealed record CreatePlaylistRequest(string Title, string? Description = null, bool IsPrivate = true);
public sealed record UpdatePlaylistRequest(string? Title, string? Description, bool? IsPrivate);
public sealed record AddPlaylistItemRequest(Guid VideoId);
public sealed record UpdateWatchProgressRequest(int PositionSeconds, int DurationSeconds);
public sealed record UpdateSubscriptionNotificationsRequest(bool Enabled);

public sealed class NotificationWriter(EngagementDbContext db) : INotificationWriter
{
    public async Task CreateNotificationAsync(
        Guid userId, string type, string title, string body, Guid? referenceId = null, CancellationToken ct = default)
    {
        db.Notifications.Add(new Notification
        {
            UserId = userId,
            Type = type,
            Title = title,
            Body = body,
            ReferenceId = referenceId
        });
        await db.SaveChangesAsync(ct);
    }
}

public sealed class EngagementModule : IVyroModule
{
    public string Name => "Engagement";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddVyroModuleDbContext<EngagementDbContext>(configuration, EngagementDbContext.SchemaName);
        services.AddScoped<INotificationWriter, NotificationWriter>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        MapReactions(endpoints);
        MapComments(endpoints);
        MapSubscriptions(endpoints);
        MapPlaylists(endpoints);
        MapHistory(endpoints);
        MapNotifications(endpoints);
    }

    private static void MapReactions(IEndpointRouteBuilder endpoints)
    {
        var g = endpoints.MapGroup("/api/v1/reactions")
            .WithTags("Reactions")
            .RequireAuthorization("RequireAuthenticatedUser")
            .RequireRateLimiting("api-default");

        g.MapGet("/videos/{videoId:guid}/me", async (Guid videoId, ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var r = await db.VideoReactions.AsNoTracking()
                .FirstOrDefaultAsync(x => x.UserId == user.UserId!.Value && x.VideoId == videoId, ct);
            return Results.Ok(new { value = r?.Value });
        });

        g.MapPut("/videos/{videoId:guid}", async (Guid videoId, SetReactionRequest req, ICurrentUser user, EngagementDbContext db, IVideoLookup videoLookup, HttpContext ctx, CancellationToken ct) =>
        {
            var normalized = req.Value?.Trim() switch
            {
                var v when string.Equals(v, "Like", StringComparison.OrdinalIgnoreCase) => "Like",
                var v when string.Equals(v, "Dislike", StringComparison.OrdinalIgnoreCase) => "Dislike",
                _ => null
            };
            if (normalized is null)
                return Error.Validation("reaction.invalid", "Reaction must be Like or Dislike.").ToProblemHttpResult(ctx.TraceIdentifier);

            var userId = user.UserId!.Value;
            var existing = await db.VideoReactions.FirstOrDefaultAsync(x => x.UserId == userId && x.VideoId == videoId, ct);
            if (existing is null)
            {
                db.VideoReactions.Add(new VideoReaction { UserId = userId, VideoId = videoId, Value = normalized });
                await db.SaveChangesAsync(ct);
                await videoLookup.UpdateVideoStatsAsync(videoId,
                    likeDelta: normalized == "Like" ? 1 : 0,
                    dislikeDelta: normalized == "Dislike" ? 1 : 0, ct: ct);
            }
            else if (existing.Value != normalized)
            {
                var prev = existing.Value;
                existing.Value = normalized;
                await db.SaveChangesAsync(ct);
                await videoLookup.UpdateVideoStatsAsync(videoId,
                    likeDelta: normalized == "Like" ? 1 : (prev == "Like" ? -1 : 0),
                    dislikeDelta: normalized == "Dislike" ? 1 : (prev == "Dislike" ? -1 : 0), ct: ct);
            }
            return Results.Ok(new { videoId, value = normalized });
        });

        g.MapDelete("/videos/{videoId:guid}", async (Guid videoId, ICurrentUser user, EngagementDbContext db, IVideoLookup videoLookup, CancellationToken ct) =>
        {
            var existing = await db.VideoReactions.FirstOrDefaultAsync(x => x.UserId == user.UserId!.Value && x.VideoId == videoId, ct);
            if (existing is not null)
            {
                var prev = existing.Value;
                db.VideoReactions.Remove(existing);
                await db.SaveChangesAsync(ct);
                await videoLookup.UpdateVideoStatsAsync(videoId,
                    likeDelta: prev == "Like" ? -1 : 0,
                    dislikeDelta: prev == "Dislike" ? -1 : 0, ct: ct);
            }
            return Results.NoContent();
        });

        g.MapPut("/comments/{commentId:guid}", async (Guid commentId, ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var userId = user.UserId!.Value;
            var comment = await db.Comments.FirstOrDefaultAsync(c => c.Id == commentId, ct);
            if (comment is null) return Error.NotFound("comment.not_found", "Comment not found.").ToProblemHttpResult();

            var existing = await db.CommentReactions.FirstOrDefaultAsync(r => r.UserId == userId && r.CommentId == commentId, ct);
            if (existing is null)
            {
                db.CommentReactions.Add(new CommentReaction { UserId = userId, CommentId = commentId });
                comment.LikeCount += 1;
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { liked = true, likeCount = comment.LikeCount });
            }
            db.CommentReactions.Remove(existing);
            comment.LikeCount = Math.Max(0, comment.LikeCount - 1);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { liked = false, likeCount = comment.LikeCount });
        });
    }

    private static void MapComments(IEndpointRouteBuilder endpoints)
    {
        var g = endpoints.MapGroup("/api/v1/comments").WithTags("Comments").RequireRateLimiting("api-default");

        g.MapGet("/", async (Guid videoId, Guid? parentCommentId, int? pageSize, EngagementDbContext db, CancellationToken ct) =>
        {
            var size = Math.Clamp(pageSize ?? 30, 1, 100);
            var items = await db.Comments.AsNoTracking()
                .Where(c => c.VideoId == videoId && c.ParentCommentId == parentCommentId)
                .OrderByDescending(c => c.CreatedAtUtc)
                .Take(size)
                .Select(c => new
                {
                    c.Id, c.VideoId, c.AuthorUserId, c.AuthorUsername, c.ParentCommentId,
                    c.Body, c.LikeCount, c.IsEdited, c.CreatedAtUtc
                })
                .ToListAsync(ct);
            return Results.Ok(items);
        }).AllowAnonymous();

        g.MapPost("/", async (CreateCommentRequest req, ICurrentUser user, EngagementDbContext db, IVideoLookup videoLookup, INotificationWriter notifications, HttpContext ctx, CancellationToken ct) =>
        {
            var body = req.Body?.Trim() ?? string.Empty;
            if (body.Length is < 1 or > 2000)
                return Error.Validation("comment.invalid_body", "Comment must be 1-2000 characters.").ToProblemHttpResult(ctx.TraceIdentifier);

            var userId = user.UserId!.Value;
            var comment = new VideoComment
            {
                VideoId = req.VideoId,
                AuthorUserId = userId,
                AuthorUsername = user.Username ?? "user",
                ParentCommentId = req.ParentCommentId,
                Body = body
            };
            db.Comments.Add(comment);
            await db.SaveChangesAsync(ct);
            await videoLookup.UpdateVideoStatsAsync(req.VideoId, commentDelta: 1, ct: ct);

            if (req.ParentCommentId.HasValue)
            {
                var parent = await db.Comments.AsNoTracking().FirstOrDefaultAsync(c => c.Id == req.ParentCommentId.Value, ct);
                if (parent is not null && parent.AuthorUserId != userId)
                {
                    await notifications.CreateNotificationAsync(
                        parent.AuthorUserId, "CommentReply", "New reply to your comment",
                        $"{comment.AuthorUsername} replied: {body[..Math.Min(80, body.Length)]}", req.VideoId, ct);
                }
            }

            return Results.Created($"/api/v1/comments/{comment.Id}", new
            {
                comment.Id, comment.VideoId, comment.AuthorUserId, comment.AuthorUsername,
                comment.ParentCommentId, comment.Body, comment.LikeCount, comment.IsEdited, comment.CreatedAtUtc
            });
        }).RequireAuthorization("RequireAuthenticatedUser");

        g.MapPatch("/{id:guid}", async (Guid id, UpdateCommentRequest req, ICurrentUser user, EngagementDbContext db, HttpContext ctx, CancellationToken ct) =>
        {
            var body = req.Body?.Trim() ?? string.Empty;
            if (body.Length is < 1 or > 2000)
                return Error.Validation("comment.invalid_body", "Comment must be 1-2000 characters.").ToProblemHttpResult(ctx.TraceIdentifier);

            var comment = await db.Comments.FirstOrDefaultAsync(c => c.Id == id, ct);
            if (comment is null) return Error.NotFound("comment.not_found", "Comment not found.").ToProblemHttpResult(ctx.TraceIdentifier);
            if (comment.AuthorUserId != user.UserId!.Value)
                return Error.Forbidden("comment.forbidden", "You can only edit your own comments.").ToProblemHttpResult(ctx.TraceIdentifier);

            comment.Body = body;
            comment.IsEdited = true;
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { comment.Id, comment.Body, comment.IsEdited });
        }).RequireAuthorization("RequireAuthenticatedUser");

        g.MapDelete("/{id:guid}", async (Guid id, ICurrentUser user, EngagementDbContext db, IVideoLookup videoLookup, HttpContext ctx, CancellationToken ct) =>
        {
            var comment = await db.Comments.FirstOrDefaultAsync(c => c.Id == id, ct);
            if (comment is null) return Error.NotFound("comment.not_found", "Comment not found.").ToProblemHttpResult(ctx.TraceIdentifier);
            if (comment.AuthorUserId != user.UserId!.Value && !user.IsModerator)
                return Error.Forbidden("comment.forbidden", "You can only delete your own comments.").ToProblemHttpResult(ctx.TraceIdentifier);

            comment.IsDeleted = true;
            await db.SaveChangesAsync(ct);
            await videoLookup.UpdateVideoStatsAsync(comment.VideoId, commentDelta: -1, ct: ct);
            return Results.NoContent();
        }).RequireAuthorization("RequireAuthenticatedUser");
    }

    private static void MapSubscriptions(IEndpointRouteBuilder endpoints)
    {
        var g = endpoints.MapGroup("/api/v1/subscriptions")
            .WithTags("Subscriptions")
            .RequireAuthorization("RequireAuthenticatedUser")
            .RequireRateLimiting("api-default");

        g.MapGet("/", async (ICurrentUser user, EngagementDbContext db, IChannelLookup channelLookup, CancellationToken ct) =>
        {
            var subs = await db.Subscriptions.AsNoTracking()
                .Where(s => s.SubscriberUserId == user.UserId!.Value)
                .ToListAsync(ct);
            var list = new List<object>();
            foreach (var s in subs)
            {
                var ch = await channelLookup.GetChannelSummaryAsync(s.ChannelId, ct);
                if (ch is not null)
                    list.Add(new { ch.Id, ch.Handle, ch.Name, ch.AvatarUrl, ch.SubscriberCount, s.NotificationsEnabled });
            }
            return Results.Ok(list);
        });

        g.MapPut("/{channelId:guid}", async (Guid channelId, ICurrentUser user, EngagementDbContext db, IChannelLookup channelLookup, CancellationToken ct) =>
        {
            var channel = await channelLookup.GetChannelSummaryAsync(channelId, ct);
            if (channel is null) return Error.NotFound("channel.not_found", "Channel not found.").ToProblemHttpResult();

            var userId = user.UserId!.Value;
            var existing = await db.Subscriptions.FirstOrDefaultAsync(s => s.SubscriberUserId == userId && s.ChannelId == channelId, ct);
            if (existing is null)
            {
                db.Subscriptions.Add(new Subscription { SubscriberUserId = userId, ChannelId = channelId, NotificationsEnabled = true });
                await db.SaveChangesAsync(ct);
                await channelLookup.AdjustSubscriberCountAsync(channelId, +1, ct);
            }
            return Results.Ok(new { channelId, subscribed = true });
        });

        g.MapDelete("/{channelId:guid}", async (Guid channelId, ICurrentUser user, EngagementDbContext db, IChannelLookup channelLookup, CancellationToken ct) =>
        {
            var existing = await db.Subscriptions.FirstOrDefaultAsync(s => s.SubscriberUserId == user.UserId!.Value && s.ChannelId == channelId, ct);
            if (existing is not null)
            {
                db.Subscriptions.Remove(existing);
                await db.SaveChangesAsync(ct);
                await channelLookup.AdjustSubscriberCountAsync(channelId, -1, ct);
            }
            return Results.NoContent();
        });

        g.MapPatch("/{channelId:guid}/notifications", async (Guid channelId, UpdateSubscriptionNotificationsRequest req, ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var existing = await db.Subscriptions.FirstOrDefaultAsync(s => s.SubscriberUserId == user.UserId!.Value && s.ChannelId == channelId, ct);
            if (existing is null) return Error.NotFound("subscription.not_found", "Not subscribed.").ToProblemHttpResult();
            existing.NotificationsEnabled = req.Enabled;
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { channelId, notificationsEnabled = req.Enabled });
        });

        g.MapGet("/feed", async (ICurrentUser user, EngagementDbContext db, IVideoLookup videoLookup, CancellationToken ct) =>
        {
            var channelIds = await db.Subscriptions.AsNoTracking()
                .Where(s => s.SubscriberUserId == user.UserId!.Value)
                .Select(s => s.ChannelId)
                .ToListAsync(ct);
            var videos = await videoLookup.GetPublishedByChannelIdsAsync(channelIds, 40, ct);
            return Results.Ok(videos);
        });
    }

    private static void MapPlaylists(IEndpointRouteBuilder endpoints)
    {
        var g = endpoints.MapGroup("/api/v1/playlists")
            .WithTags("Playlists")
            .RequireAuthorization("RequireAuthenticatedUser")
            .RequireRateLimiting("api-default");

        g.MapGet("/", async (ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var lists = await db.Playlists.AsNoTracking()
                .Include(p => p.Items)
                .Where(p => p.OwnerUserId == user.UserId!.Value)
                .OrderByDescending(p => p.IsSystemWatchLater)
                .ThenByDescending(p => p.UpdatedAtUtc)
                .Select(p => new { p.Id, p.Title, p.Description, p.IsPrivate, p.IsSystemWatchLater, itemCount = p.Items.Count })
                .ToListAsync(ct);
            return Results.Ok(lists);
        });

        g.MapPost("/", async (CreatePlaylistRequest req, ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var title = req.Title?.Trim() ?? string.Empty;
            if (title.Length is < 1 or > 120)
                return Error.Validation("playlist.invalid_title", "Title must be 1-120 characters.").ToProblemHttpResult();
            var playlist = new Playlist { OwnerUserId = user.UserId!.Value, Title = title, Description = req.Description?.Trim(), IsPrivate = req.IsPrivate };
            db.Playlists.Add(playlist);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/playlists/{playlist.Id}", new { playlist.Id, playlist.Title, playlist.Description, playlist.IsPrivate, itemCount = 0 });
        });

        g.MapGet("/{id:guid}", async (Guid id, ICurrentUser user, EngagementDbContext db, IVideoLookup videoLookup, CancellationToken ct) =>
        {
            var p = await db.Playlists.AsNoTracking().Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id, ct);
            if (p is null) return Error.NotFound("playlist.not_found", "Playlist not found.").ToProblemHttpResult();
            if (p.IsPrivate && p.OwnerUserId != user.UserId!.Value)
                return Error.Forbidden("playlist.forbidden", "Private playlist.").ToProblemHttpResult();

            var orderedIds = p.Items.OrderBy(i => i.SortOrder).Select(i => i.VideoId).ToList();
            var videos = await videoLookup.GetVideosByIdsAsync(orderedIds, ct);
            return Results.Ok(new { p.Id, p.Title, p.Description, p.IsPrivate, p.IsSystemWatchLater, videos });
        });

        g.MapPost("/{id:guid}/items", async (Guid id, AddPlaylistItemRequest req, ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var p = await db.Playlists.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id, ct);
            if (p is null) return Error.NotFound("playlist.not_found", "Playlist not found.").ToProblemHttpResult();
            if (p.OwnerUserId != user.UserId!.Value) return Error.Forbidden("playlist.forbidden", "Not owner.").ToProblemHttpResult();

            if (!p.Items.Any(i => i.VideoId == req.VideoId))
            {
                db.PlaylistVideos.Add(new PlaylistVideo { PlaylistId = id, VideoId = req.VideoId, SortOrder = p.Items.Count });
                await db.SaveChangesAsync(ct);
            }
            return Results.Ok(new { playlistId = id, req.VideoId });
        });

        g.MapDelete("/{id:guid}/items/{videoId:guid}", async (Guid id, Guid videoId, ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var p = await db.Playlists.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (p is null) return Error.NotFound("playlist.not_found", "Playlist not found.").ToProblemHttpResult();
            if (p.OwnerUserId != user.UserId!.Value) return Error.Forbidden("playlist.forbidden", "Not owner.").ToProblemHttpResult();

            var item = await db.PlaylistVideos.FirstOrDefaultAsync(i => i.PlaylistId == id && i.VideoId == videoId, ct);
            if (item is not null) { db.PlaylistVideos.Remove(item); await db.SaveChangesAsync(ct); }
            return Results.NoContent();
        });

        g.MapPost("/watch-later/{videoId:guid}", async (Guid videoId, ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var userId = user.UserId!.Value;
            var wl = await db.Playlists.Include(p => p.Items)
                .FirstOrDefaultAsync(p => p.OwnerUserId == userId && p.IsSystemWatchLater, ct);
            if (wl is null)
            {
                wl = new Playlist { OwnerUserId = userId, Title = "Watch Later", IsPrivate = true, IsSystemWatchLater = true };
                db.Playlists.Add(wl);
                await db.SaveChangesAsync(ct);
            }
            if (!wl.Items.Any(i => i.VideoId == videoId))
            {
                db.PlaylistVideos.Add(new PlaylistVideo { PlaylistId = wl.Id, VideoId = videoId, SortOrder = wl.Items.Count });
                await db.SaveChangesAsync(ct);
            }
            return Results.Ok(new { playlistId = wl.Id, videoId });
        });
    }

    private static void MapHistory(IEndpointRouteBuilder endpoints)
    {
        var g = endpoints.MapGroup("/api/v1/history")
            .WithTags("History")
            .RequireAuthorization("RequireAuthenticatedUser")
            .RequireRateLimiting("api-default");

        g.MapGet("/", async (ICurrentUser user, EngagementDbContext db, IVideoLookup videoLookup, CancellationToken ct) =>
        {
            var entries = await db.WatchHistory.AsNoTracking()
                .Where(h => h.UserId == user.UserId!.Value)
                .OrderByDescending(h => h.LastWatchedAtUtc)
                .Take(50)
                .ToListAsync(ct);
            var videos = (await videoLookup.GetVideosByIdsAsync(entries.Select(e => e.VideoId).ToList(), ct)).ToDictionary(v => v.Id);
            var items = entries.Where(e => videos.ContainsKey(e.VideoId)).Select(e => new
            {
                video = videos[e.VideoId], e.PositionSeconds, e.DurationSeconds, e.LastWatchedAtUtc
            });
            return Results.Ok(items);
        });

        g.MapGet("/continue-watching", async (ICurrentUser user, EngagementDbContext db, IVideoLookup videoLookup, CancellationToken ct) =>
        {
            var entries = await db.WatchHistory.AsNoTracking()
                .Where(h => h.UserId == user.UserId!.Value && h.PositionSeconds > 5 &&
                            (h.DurationSeconds == 0 || h.PositionSeconds < h.DurationSeconds - 10))
                .OrderByDescending(h => h.LastWatchedAtUtc)
                .Take(15)
                .ToListAsync(ct);
            var videos = (await videoLookup.GetVideosByIdsAsync(entries.Select(e => e.VideoId).ToList(), ct)).ToDictionary(v => v.Id);
            return Results.Ok(entries.Where(e => videos.ContainsKey(e.VideoId)).Select(e => new
            {
                video = videos[e.VideoId], e.PositionSeconds, e.DurationSeconds, e.LastWatchedAtUtc
            }));
        });

        g.MapPut("/progress/{videoId:guid}", async (Guid videoId, UpdateWatchProgressRequest req, ICurrentUser user, EngagementDbContext db, IClock clock, CancellationToken ct) =>
        {
            var userId = user.UserId!.Value;
            var entry = await db.WatchHistory.FirstOrDefaultAsync(h => h.UserId == userId && h.VideoId == videoId, ct);
            if (entry is null)
            {
                entry = new WatchHistoryEntry { UserId = userId, VideoId = videoId };
                db.WatchHistory.Add(entry);
            }
            entry.PositionSeconds = Math.Max(0, req.PositionSeconds);
            entry.DurationSeconds = Math.Max(0, req.DurationSeconds);
            entry.LastWatchedAtUtc = clock.UtcNow;
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { videoId, entry.PositionSeconds, entry.DurationSeconds });
        });

        g.MapDelete("/{videoId:guid}", async (Guid videoId, ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var entry = await db.WatchHistory.FirstOrDefaultAsync(h => h.UserId == user.UserId!.Value && h.VideoId == videoId, ct);
            if (entry is not null) { db.WatchHistory.Remove(entry); await db.SaveChangesAsync(ct); }
            return Results.NoContent();
        });

        g.MapDelete("/", async (ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var entries = await db.WatchHistory.Where(h => h.UserId == user.UserId!.Value).ToListAsync(ct);
            db.WatchHistory.RemoveRange(entries);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        g.MapGet("/liked", async (ICurrentUser user, EngagementDbContext db, IVideoLookup videoLookup, CancellationToken ct) =>
        {
            var ids = await db.VideoReactions.AsNoTracking()
                .Where(r => r.UserId == user.UserId!.Value && r.Value == "Like")
                .OrderByDescending(r => r.UpdatedAtUtc)
                .Select(r => r.VideoId)
                .ToListAsync(ct);
            return Results.Ok(await videoLookup.GetVideosByIdsAsync(ids, ct));
        });

        g.MapGet("/saved", async (ICurrentUser user, EngagementDbContext db, IVideoLookup videoLookup, CancellationToken ct) =>
        {
            var ids = await db.SavedVideos.AsNoTracking()
                .Where(s => s.UserId == user.UserId!.Value)
                .OrderByDescending(s => s.CreatedAtUtc)
                .Select(s => s.VideoId)
                .ToListAsync(ct);
            return Results.Ok(await videoLookup.GetVideosByIdsAsync(ids, ct));
        });

        g.MapPut("/saved/{videoId:guid}", async (Guid videoId, ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var userId = user.UserId!.Value;
            if (!await db.SavedVideos.AnyAsync(s => s.UserId == userId && s.VideoId == videoId, ct))
            {
                db.SavedVideos.Add(new SavedVideo { UserId = userId, VideoId = videoId });
                await db.SaveChangesAsync(ct);
            }
            return Results.Ok(new { videoId, saved = true });
        });

        g.MapDelete("/saved/{videoId:guid}", async (Guid videoId, ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var existing = await db.SavedVideos.FirstOrDefaultAsync(s => s.UserId == user.UserId!.Value && s.VideoId == videoId, ct);
            if (existing is not null) { db.SavedVideos.Remove(existing); await db.SaveChangesAsync(ct); }
            return Results.NoContent();
        });
    }

    private static void MapNotifications(IEndpointRouteBuilder endpoints)
    {
        var g = endpoints.MapGroup("/api/v1/notifications")
            .WithTags("Notifications")
            .RequireAuthorization("RequireAuthenticatedUser")
            .RequireRateLimiting("api-default");

        g.MapGet("/", async (ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var items = await db.Notifications.AsNoTracking()
                .Where(n => n.UserId == user.UserId!.Value)
                .OrderByDescending(n => n.CreatedAtUtc)
                .Take(50)
                .Select(n => new { n.Id, n.Type, n.Title, n.Body, n.ReferenceId, n.IsRead, n.CreatedAtUtc })
                .ToListAsync(ct);
            return Results.Ok(items);
        });

        g.MapPost("/{id:guid}/read", async (Guid id, ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var n = await db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == user.UserId!.Value, ct);
            if (n is not null) { n.IsRead = true; await db.SaveChangesAsync(ct); }
            return Results.NoContent();
        });

        g.MapPost("/read-all", async (ICurrentUser user, EngagementDbContext db, CancellationToken ct) =>
        {
            var items = await db.Notifications.Where(n => n.UserId == user.UserId!.Value && !n.IsRead).ToListAsync(ct);
            foreach (var n in items) n.IsRead = true;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
    }
}
