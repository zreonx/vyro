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
using Vyro.Modules.Videos.Application;
using Vyro.Modules.Videos.Infrastructure;

namespace Vyro.Modules.Videos;

public sealed class VideosModule : IVyroModule
{
    public string Name => "Videos";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddVyroModuleDbContext<VideosDbContext>(configuration, VideosDbContext.SchemaName);
        services.AddScoped<VideosService>();
        services.AddScoped<IVideoLookup>(sp => sp.GetRequiredService<VideosService>());
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var videos = endpoints.MapGroup("/api/v1/videos")
            .WithTags("Videos")
            .RequireRateLimiting("api-default");

        videos.MapGet("/status", () => Results.Ok(new { module = "videos", status = "ready", streamingProtocol = "hls" }))
            .AllowAnonymous()
            .WithName("GetVideosStatus");

        videos.MapGet("/", async (string? category, Guid? channelId, bool? isShort, string? cursor, int? pageSize, VideosService service, CancellationToken ct) =>
        {
            var page = await service.ListFeedAsync(category, channelId, isShort, cursor, pageSize ?? 20, ct);
            return Results.Ok(page);
        }).AllowAnonymous().WithName("ListVideos");

        videos.MapGet("/{id:guid}", async (Guid id, ICurrentUser currentUser, HttpContext ctx, VideosService service, CancellationToken ct) =>
        {
            var res = await service.GetDetailAsync(id, currentUser.UserId, currentUser.IsModerator, ct);
            return res.IsSuccess ? Results.Ok(res.Value) : res.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).AllowAnonymous().WithName("GetVideoDetail");

        videos.MapPatch("/{id:guid}", async (Guid id, UpdateVideoRequest req, ICurrentUser currentUser, HttpContext ctx, VideosService service, CancellationToken ct) =>
        {
            var res = await service.UpdateAsync(id, currentUser.UserId!.Value, req, ct);
            return res.IsSuccess ? Results.Ok(res.Value) : res.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).RequireAuthorization("RequireAuthenticatedUser").WithName("UpdateVideo");

        videos.MapDelete("/{id:guid}", async (Guid id, ICurrentUser currentUser, HttpContext ctx, VideosService service, CancellationToken ct) =>
        {
            var res = await service.DeleteAsync(id, currentUser.UserId!.Value, currentUser.IsModerator, ct);
            return res.IsSuccess ? Results.NoContent() : res.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).RequireAuthorization("RequireAuthenticatedUser").WithName("DeleteVideo");

        videos.MapPost("/{id:guid}/views", async (Guid id, ICurrentUser currentUser, HttpContext ctx, VideosService service, CancellationToken ct) =>
        {
            var res = await service.RecordViewAsync(id, currentUser.UserId, ct);
            return res.IsSuccess ? Results.Ok(new { viewCount = res.Value }) : res.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).AllowAnonymous().WithName("RecordVideoView");

        videos.MapGet("/{id:guid}/related", async (Guid id, int? limit, VideosService service, CancellationToken ct) =>
        {
            var items = await service.GetRelatedAsync(id, limit ?? 12, ct);
            return Results.Ok(items);
        }).AllowAnonymous().WithName("GetRelatedVideos");

        var recs = endpoints.MapGroup("/api/v1/recommendations")
            .WithTags("Recommendations")
            .RequireRateLimiting("api-default");

        recs.MapGet("/home", async (string? category, string? cursor, int? pageSize, VideosService service, CancellationToken ct) =>
        {
            var page = await service.ListFeedAsync(category, null, isShort: false, cursor, pageSize ?? 20, ct);
            return Results.Ok(page);
        }).AllowAnonymous().WithName("GetHomeFeed");

        recs.MapGet("/trending", async (string? category, int? limit, VideosService service, CancellationToken ct) =>
        {
            var res = await service.GetTrendingAsync(category, limit ?? 20, ct);
            return Results.Ok(res);
        }).AllowAnonymous().WithName("GetTrendingVideos");

        recs.MapGet("/shorts", async (string? cursor, int? pageSize, VideosService service, CancellationToken ct) =>
        {
            var page = await service.ListFeedAsync(null, null, isShort: true, cursor, pageSize ?? 15, ct);
            return Results.Ok(page);
        }).AllowAnonymous().WithName("GetShortsFeed");

        recs.MapGet("/categories", () => Results.Ok(VideosService.DefaultCategories))
            .AllowAnonymous().WithName("GetCategories");

        var search = endpoints.MapGroup("/api/v1/search")
            .WithTags("Search")
            .RequireRateLimiting("api-default");

        search.MapGet("/", async (string? q, string? type, string? category, string? sort, int? pageSize, VideosService service, CancellationToken ct) =>
        {
            var res = await service.SearchAsync(q, type, category, sort, pageSize ?? 20, ct);
            return Results.Ok(res);
        }).AllowAnonymous().WithName("SearchContent");

        search.MapGet("/suggestions", async (string? q, VideosService service, CancellationToken ct) =>
        {
            var items = await service.SuggestAsync(q, ct);
            return Results.Ok(items);
        }).AllowAnonymous().WithName("GetSearchSuggestions");
    }
}
