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
using Vyro.Modules.Uploads.Domain;
using Vyro.Modules.Uploads.Infrastructure;

namespace Vyro.Modules.Uploads;

public sealed record InitUploadRequest(
    Guid ChannelId,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Title,
    string? Description = null,
    string Category = "General",
    string Visibility = "Public",
    bool IsShort = false,
    bool IsDownloadable = true);

public sealed record UploadSessionDto(
    Guid SessionId,
    Guid VideoId,
    string Status,
    int ChunkSizeBytes,
    string UploadToken,
    IReadOnlyList<int> UploadedParts,
    string? FailureReason,
    DateTimeOffset ExpiresAtUtc);

public sealed class UploadsModule : IVyroModule
{
    public const long MaxUploadSizeBytes = 4L * 1024 * 1024 * 1024; // 4 GB
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "video/mp4", "video/webm", "video/quicktime", "video/x-matroska", "video/mp2t", "application/octet-stream"
    };

    public string Name => "Uploads";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddVyroModuleDbContext<UploadsDbContext>(configuration, UploadsDbContext.SchemaName);
        services.AddSingleton<UploadJobQueue>();
        services.AddScoped<FfmpegVideoTranscoder>();
        services.AddHostedService<VideoProcessingWorker>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/uploads")
            .WithTags("Uploads")
            .RequireRateLimiting("api-default");

        group.MapPost("/sessions", async (
            InitUploadRequest req,
            ICurrentUser currentUser,
            IChannelLookup channelLookup,
            IVideoLookup videoLookup,
            ITokenService tokenService,
            IClock clock,
            UploadsDbContext db,
            HttpContext ctx,
            CancellationToken ct) =>
        {
            var userId = currentUser.UserId!.Value;
            if (req.SizeBytes <= 0 || req.SizeBytes > MaxUploadSizeBytes)
                return Error.Validation("upload.invalid_size", "File size must be between 1 byte and 4 GB.").ToProblemHttpResult(ctx.TraceIdentifier);
            if (!AllowedContentTypes.Contains(req.ContentType))
                return Error.Validation("upload.invalid_type", "Unsupported video content type.").ToProblemHttpResult(ctx.TraceIdentifier);
            if (string.IsNullOrWhiteSpace(req.Title) || req.Title.Trim().Length < 2)
                return Error.Validation("upload.invalid_title", "Title must be at least 2 characters.").ToProblemHttpResult(ctx.TraceIdentifier);

            var channel = await channelLookup.GetChannelSummaryAsync(req.ChannelId, ct);
            if (channel is null)
                return Error.NotFound("channel.not_found", "Channel not found.").ToProblemHttpResult(ctx.TraceIdentifier);
            if (channel.OwnerUserId != userId)
                return Error.Forbidden("upload.forbidden", "You do not own this channel.").ToProblemHttpResult(ctx.TraceIdentifier);

            var videoId = await videoLookup.EnsureDraftVideoAsync(new CreateDraftVideoRequest(
                channel.Id, userId, channel.Handle, channel.Name, channel.AvatarUrl,
                req.Title, req.Description, req.Category, req.Visibility, req.IsShort, req.IsDownloadable), ct);

            var expires = clock.UtcNow.AddHours(6);
            var session = new UploadSession
            {
                VideoId = videoId,
                ChannelId = channel.Id,
                OwnerUserId = userId,
                FileName = Path.GetFileName(string.IsNullOrWhiteSpace(req.FileName) ? "video.mp4" : req.FileName),
                ContentType = req.ContentType,
                ExpectedSizeBytes = req.SizeBytes,
                ChunkSizeBytes = 1024 * 1024,
                Status = UploadSessionStatus.Initiated,
                ExpiresAtUtc = expires
            };
            db.Sessions.Add(session);
            await db.SaveChangesAsync(ct);

            var token = tokenService.CreateScopedUploadToken(session.Id, userId, expires);
            return Results.Created($"/api/v1/uploads/sessions/{session.Id}", new UploadSessionDto(
                session.Id, videoId, session.Status.ToString(), session.ChunkSizeBytes, token, [], null, expires));
        }).RequireAuthorization("RequireAuthenticatedUser").WithName("InitUploadSession");

        group.MapGet("/sessions/{id:guid}", async (
            Guid id,
            ICurrentUser currentUser,
            UploadsDbContext db,
            ITokenService tokenService,
            HttpContext ctx,
            CancellationToken ct) =>
        {
            var session = await db.Sessions.AsNoTracking().Include(s => s.Parts).FirstOrDefaultAsync(s => s.Id == id, ct);
            if (session is null)
                return Error.NotFound("upload.not_found", "Upload session not found.").ToProblemHttpResult(ctx.TraceIdentifier);
            if (session.OwnerUserId != currentUser.UserId!.Value)
                return Error.Forbidden("upload.forbidden", "Not authorized.").ToProblemHttpResult(ctx.TraceIdentifier);

            var token = tokenService.CreateScopedUploadToken(session.Id, session.OwnerUserId, session.ExpiresAtUtc);
            return Results.Ok(new UploadSessionDto(
                session.Id, session.VideoId, session.Status.ToString(), session.ChunkSizeBytes, token,
                session.Parts.OrderBy(p => p.PartNumber).Select(p => p.PartNumber).ToList(),
                session.FailureReason, session.ExpiresAtUtc));
        }).RequireAuthorization("RequireAuthenticatedUser").WithName("GetUploadSession");

        group.MapPut("/sessions/{id:guid}/parts/{partNumber:int}", async (
            Guid id,
            int partNumber,
            ICurrentUser currentUser,
            ITokenService tokenService,
            IMediaStorage storage,
            UploadsDbContext db,
            HttpContext ctx,
            CancellationToken ct) =>
        {
            if (partNumber < 1 || partNumber > 10_000)
                return Error.Validation("upload.invalid_part", "Invalid part number.").ToProblemHttpResult(ctx.TraceIdentifier);

            var session = await db.Sessions.Include(s => s.Parts).FirstOrDefaultAsync(s => s.Id == id, ct);
            if (session is null)
                return Error.NotFound("upload.not_found", "Upload session not found.").ToProblemHttpResult(ctx.TraceIdentifier);

            var uploadToken = ctx.Request.Headers["X-Upload-Token"].FirstOrDefault();
            var authorized = (currentUser.IsAuthenticated && currentUser.UserId == session.OwnerUserId)
                || (!string.IsNullOrEmpty(uploadToken) && tokenService.ValidateScopedUploadToken(id, uploadToken));

            if (!authorized)
                return Error.Unauthorized("upload.unauthorized", "Valid owner JWT or scoped upload token required.").ToProblemHttpResult(ctx.TraceIdentifier);

            if (session.Status is UploadSessionStatus.Completed or UploadSessionStatus.Cancelled)
                return Error.Conflict("upload.closed", "Upload session is no longer accepting parts.").ToProblemHttpResult(ctx.TraceIdentifier);

            var storageKey = await storage.SavePartAsync(id, partNumber, ctx.Request.Body, ct);
            var size = ctx.Request.ContentLength ?? 0;

            var existingPart = session.Parts.FirstOrDefault(p => p.PartNumber == partNumber);
            if (existingPart is null)
            {
                db.Parts.Add(new UploadPart
                {
                    UploadSessionId = id,
                    PartNumber = partNumber,
                    SizeBytes = size,
                    StorageKey = storageKey
                });
            }
            else
            {
                existingPart.SizeBytes = size;
                existingPart.StorageKey = storageKey;
            }

            session.Status = UploadSessionStatus.Uploading;
            await db.SaveChangesAsync(ct);

            return Results.Ok(new { sessionId = id, partNumber, sizeBytes = size });
        }).AllowAnonymous().WithName("UploadPart");

        group.MapPost("/sessions/{id:guid}/complete", async (
            Guid id,
            ICurrentUser currentUser,
            IMediaStorage storage,
            UploadsDbContext db,
            IVideoLookup videoLookup,
            FfmpegVideoTranscoder transcoder,
            IClock clock,
            HttpContext ctx,
            CancellationToken ct) =>
        {
            var session = await db.Sessions.Include(s => s.Parts).FirstOrDefaultAsync(s => s.Id == id, ct);
            if (session is null)
                return Error.NotFound("upload.not_found", "Upload session not found.").ToProblemHttpResult(ctx.TraceIdentifier);
            if (session.OwnerUserId != currentUser.UserId!.Value)
                return Error.Forbidden("upload.forbidden", "Not authorized.").ToProblemHttpResult(ctx.TraceIdentifier);
            if (session.Parts.Count == 0)
                return Error.Validation("upload.no_parts", "No uploaded parts found for this session.").ToProblemHttpResult(ctx.TraceIdentifier);

            var orderedParts = session.Parts.OrderBy(p => p.PartNumber).Select(p => p.PartNumber).ToList();
            var assembledKey = await storage.AssemblePartsAsync(session.Id, session.FileName, orderedParts, ct);

            // Validate video container magic bytes
            bool validContainer;
            await using (var stream = await storage.OpenReadAsync(assembledKey, ct))
            {
                var header = new byte[16];
                var read = stream is null ? 0 : await stream.ReadAsync(header, ct);
                validContainer = VideoContainerValidator.IsSupportedVideoHeader(header.AsSpan(0, read));
            }

            if (!validContainer)
            {
                session.Status = UploadSessionStatus.Failed;
                session.FailureReason = "Invalid or unsupported video container file.";
                await videoLookup.MarkVideoFailedAsync(session.VideoId, ct);
                await storage.DeletePrefixAsync($"uploads/{session.Id:N}", ct);
                await db.SaveChangesAsync(ct);
                return Error.Validation("upload.invalid_video_container", session.FailureReason).ToProblemHttpResult(ctx.TraceIdentifier);
            }

            session.AssembledObjectKey = assembledKey;
            session.Status = UploadSessionStatus.Processing;

            var job = new VideoProcessingJob
            {
                UploadSessionId = session.Id,
                VideoId = session.VideoId,
                SourceObjectKey = assembledKey,
                Status = "Processing"
            };
            db.Jobs.Add(job);
            await db.SaveChangesAsync(ct);

            // Process inline cleanly when FFmpeg is absent/fast; in production this runs on dedicated worker pool
            try
            {
                var result = await transcoder.ProcessAsync(session.VideoId, assembledKey, ct);
                await videoLookup.MarkVideoReadyAsync(
                    session.VideoId, result.DurationSeconds, result.ThumbnailUrl,
                    result.HlsManifestUrl, result.DirectMediaUrl, result.Variants, ct);
                job.Status = "Completed";
                job.CompletedAtUtc = clock.UtcNow;
                session.Status = UploadSessionStatus.Completed;
            }
            catch (Exception ex)
            {
                job.Status = "Failed";
                job.ErrorMessage = ex.Message;
                session.Status = UploadSessionStatus.Failed;
                session.FailureReason = ex.Message;
                await videoLookup.MarkVideoFailedAsync(session.VideoId, ct);
            }

            await db.SaveChangesAsync(ct);

            return Results.Ok(new
            {
                sessionId = session.Id,
                videoId = session.VideoId,
                status = session.Status.ToString(),
                failureReason = session.FailureReason
            });
        }).RequireAuthorization("RequireAuthenticatedUser").WithName("CompleteUploadSession");

        group.MapDelete("/sessions/{id:guid}", async (
            Guid id,
            ICurrentUser currentUser,
            IMediaStorage storage,
            UploadsDbContext db,
            HttpContext ctx,
            CancellationToken ct) =>
        {
            var session = await db.Sessions.FirstOrDefaultAsync(s => s.Id == id, ct);
            if (session is null)
                return Error.NotFound("upload.not_found", "Upload session not found.").ToProblemHttpResult(ctx.TraceIdentifier);
            if (session.OwnerUserId != currentUser.UserId!.Value)
                return Error.Forbidden("upload.forbidden", "Not authorized.").ToProblemHttpResult(ctx.TraceIdentifier);

            session.Status = UploadSessionStatus.Cancelled;
            await storage.DeletePrefixAsync($"uploads/{id:N}", ct);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequireAuthorization("RequireAuthenticatedUser").WithName("CancelUploadSession");
    }
}
