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
using Vyro.Modules.Moderation.Domain;
using Vyro.Modules.Moderation.Infrastructure;

namespace Vyro.Modules.Moderation;

public sealed record CreateReportRequest(string TargetType, Guid TargetId, string Reason, string? Details = null);
public sealed record TakeModerationActionRequest(string TargetType, Guid TargetId, string Action, string? Note = null);

public sealed class ModerationModule : IVyroModule
{
    public string Name => "Moderation";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddVyroModuleDbContext<ModerationDbContext>(configuration, ModerationDbContext.SchemaName);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var g = endpoints.MapGroup("/api/v1/moderation")
            .WithTags("Moderation")
            .RequireRateLimiting("api-default");

        g.MapPost("/reports", async (CreateReportRequest req, ICurrentUser user, ModerationDbContext db, HttpContext ctx, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(req.Reason))
                return Error.Validation("report.invalid_reason", "Reason is required.").ToProblemHttpResult(ctx.TraceIdentifier);

            var report = new ContentReport
            {
                ReporterUserId = user.UserId!.Value,
                TargetType = req.TargetType.Trim(),
                TargetId = req.TargetId,
                Reason = req.Reason.Trim(),
                Details = req.Details?.Trim(),
                Status = "Open"
            };
            db.Reports.Add(report);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/moderation/reports/{report.Id}", new { report.Id, report.Status });
        }).RequireAuthorization("RequireAuthenticatedUser");

        g.MapGet("/reports/mine", async (ICurrentUser user, ModerationDbContext db, CancellationToken ct) =>
        {
            var list = await db.Reports.AsNoTracking()
                .Where(r => r.ReporterUserId == user.UserId!.Value)
                .OrderByDescending(r => r.CreatedAtUtc)
                .ToListAsync(ct);
            return Results.Ok(list);
        }).RequireAuthorization("RequireAuthenticatedUser");

        g.MapGet("/reports", async (ModerationDbContext db, CancellationToken ct) =>
        {
            var list = await db.Reports.AsNoTracking()
                .OrderByDescending(r => r.CreatedAtUtc)
                .Take(100)
                .ToListAsync(ct);
            return Results.Ok(list);
        }).RequireAuthorization("RequireModerator");

        g.MapPost("/actions", async (TakeModerationActionRequest req, ICurrentUser user, ModerationDbContext db, IVideoLookup videoLookup, CancellationToken ct) =>
        {
            if (string.Equals(req.TargetType, "Video", StringComparison.OrdinalIgnoreCase))
            {
                var targetStatus = req.Action.ToLowerInvariant() switch
                {
                    "restrict" => "Restricted",
                    "remove" => "Removed",
                    "restore" => "Published",
                    _ => null
                };
                if (targetStatus is null)
                    return Error.Validation("moderation.invalid_action", "Action must be Restrict, Remove, or Restore.").ToProblemHttpResult();
                await videoLookup.ApplyVideoModerationAsync(req.TargetId, targetStatus, ct);
            }

            var action = new ModerationAction
            {
                ModeratorUserId = user.UserId!.Value,
                TargetType = req.TargetType.Trim(),
                TargetId = req.TargetId,
                Action = req.Action.Trim(),
                Note = req.Note?.Trim()
            };
            db.Actions.Add(action);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { action.Id, action.Action, action.TargetType, action.TargetId });
        }).RequireAuthorization("RequireModerator");
    }
}
