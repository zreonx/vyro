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
using Vyro.Modules.Channels.Application;
using Vyro.Modules.Channels.Infrastructure;

namespace Vyro.Modules.Channels;

public sealed class ChannelsModule : IVyroModule
{
    public string Name => "Channels";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddVyroModuleDbContext<ChannelsDbContext>(configuration, ChannelsDbContext.SchemaName);
        services.AddScoped<ChannelsService>();
        services.AddScoped<IChannelLookup>(sp => sp.GetRequiredService<ChannelsService>());
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/channels")
            .WithTags("Channels")
            .RequireRateLimiting("api-default");

        group.MapGet("/status", () => Results.Ok(new { module = "channels", status = "ready" }))
            .AllowAnonymous()
            .WithName("GetChannelsStatus");

        group.MapGet("/me", async (ICurrentUser currentUser, ChannelsService service, CancellationToken ct) =>
        {
            var list = await service.GetMineAsync(currentUser.UserId!.Value, ct);
            return Results.Ok(list);
        }).RequireAuthorization("RequireAuthenticatedUser").WithName("GetMyChannels");

        group.MapPost("/", async (CreateChannelRequest req, ICurrentUser currentUser, HttpContext ctx, ChannelsService service, CancellationToken ct) =>
        {
            var res = await service.CreateAsync(currentUser.UserId!.Value, req, ct);
            return res.IsSuccess
                ? Results.Created($"/api/v1/channels/{res.Value.Handle}", res.Value)
                : res.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).RequireAuthorization("RequireAuthenticatedUser").WithName("CreateChannel");

        group.MapGet("/by-id/{id:guid}", async (Guid id, HttpContext ctx, ChannelsService service, CancellationToken ct) =>
        {
            var res = await service.GetByIdAsync(id, ct);
            return res.IsSuccess ? Results.Ok(res.Value) : res.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).AllowAnonymous().WithName("GetChannelById");

        group.MapGet("/{handle}", async (string handle, HttpContext ctx, ChannelsService service, CancellationToken ct) =>
        {
            var res = await service.GetByHandleAsync(handle, ct);
            return res.IsSuccess ? Results.Ok(res.Value) : res.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).AllowAnonymous().WithName("GetChannelByHandle");

        group.MapPatch("/{id:guid}", async (Guid id, UpdateChannelRequest req, ICurrentUser currentUser, HttpContext ctx, ChannelsService service, CancellationToken ct) =>
        {
            var res = await service.UpdateAsync(id, currentUser.UserId!.Value, req, ct);
            return res.IsSuccess ? Results.Ok(res.Value) : res.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).RequireAuthorization("RequireAuthenticatedUser").WithName("UpdateChannel");
    }
}
