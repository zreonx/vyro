using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Vyro.BuildingBlocks.Abstractions;
using Vyro.BuildingBlocks.Persistence;
using Vyro.BuildingBlocks.Security;
using Vyro.Modules.Identity.Application;
using Vyro.Modules.Identity.Infrastructure;

namespace Vyro.Modules.Identity;

public sealed class IdentityModule : IVyroModule
{
    public string Name => "Identity";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddVyroModuleDbContext<IdentityDbContext>(configuration, IdentityDbContext.SchemaName);
        services.AddScoped<IdentityService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/api/v1/auth")
            .WithTags("Auth")
            .RequireRateLimiting("auth-strict");

        auth.MapGet("/status", () => Results.Ok(new
        {
            module = "identity",
            status = "ready",
            passwordAlgorithm = "pbkdf2-sha512",
            refreshTokenRotation = true,
            reuseDetection = true
        })).AllowAnonymous().WithName("GetAuthStatus");

        auth.MapPost("/register", async (RegisterRequest req, HttpContext ctx, IdentityService service, CancellationToken ct) =>
        {
            var result = await service.RegisterAsync(req, ctx.Connection.RemoteIpAddress?.ToString(), ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/users/me", result.Value)
                : result.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).AllowAnonymous().WithName("Register");

        auth.MapPost("/login", async (LoginRequest req, HttpContext ctx, IdentityService service, CancellationToken ct) =>
        {
            var result = await service.LoginAsync(req, ctx.Connection.RemoteIpAddress?.ToString(), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).AllowAnonymous().WithName("Login");

        auth.MapPost("/refresh", async (RefreshTokenRequest req, HttpContext ctx, IdentityService service, CancellationToken ct) =>
        {
            var result = await service.RefreshAsync(req, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).AllowAnonymous().WithName("RefreshToken");

        auth.MapPost("/logout", async (LogoutRequest req, IdentityService service, CancellationToken ct) =>
        {
            await service.LogoutAsync(req.RefreshToken, ct);
            return Results.NoContent();
        }).AllowAnonymous().WithName("Logout");

        auth.MapPost("/password-reset/request", async (PasswordResetRequestDto req, IdentityService service, CancellationToken ct) =>
        {
            var res = await service.RequestPasswordResetAsync(req, ct);
            return Results.Ok(new { message = "If that account exists, a reset token has been created.", devToken = res.Value });
        }).AllowAnonymous().WithName("RequestPasswordReset");

        auth.MapPost("/password-reset/confirm", async (PasswordResetConfirmDto req, HttpContext ctx, IdentityService service, CancellationToken ct) =>
        {
            var res = await service.ConfirmPasswordResetAsync(req, ct);
            return res.IsSuccess ? Results.NoContent() : res.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).AllowAnonymous().WithName("ConfirmPasswordReset");

        auth.MapPost("/email/verify", async (VerifyEmailRequest req, HttpContext ctx, IdentityService service, CancellationToken ct) =>
        {
            var res = await service.VerifyEmailAsync(req, ct);
            return res.IsSuccess ? Results.NoContent() : res.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).AllowAnonymous().WithName("VerifyEmail");

        auth.MapGet("/me", (ICurrentUser currentUser) => Results.Ok(new
        {
            userId = currentUser.UserId,
            username = currentUser.Username,
            role = currentUser.Role
        })).RequireAuthorization("RequireAuthenticatedUser").WithName("GetCurrentUserProbe");

        var users = endpoints.MapGroup("/api/v1/users")
            .WithTags("Users")
            .RequireAuthorization("RequireAuthenticatedUser")
            .RequireRateLimiting("api-default");

        users.MapGet("/me", async (ICurrentUser currentUser, HttpContext ctx, IdentityService service, CancellationToken ct) =>
        {
            var res = await service.GetMeAsync(currentUser.UserId!.Value, ct);
            return res.IsSuccess ? Results.Ok(res.Value) : res.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).WithName("GetMyProfile");

        users.MapPatch("/me", async (UpdateProfileRequest req, ICurrentUser currentUser, HttpContext ctx, IdentityService service, CancellationToken ct) =>
        {
            var res = await service.UpdateProfileAsync(currentUser.UserId!.Value, req, ct);
            return res.IsSuccess ? Results.Ok(res.Value) : res.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).WithName("UpdateMyProfile");

        users.MapGet("/me/sessions", async (ICurrentUser currentUser, IdentityService service, CancellationToken ct) =>
        {
            var sessions = await service.GetSessionsAsync(currentUser.UserId!.Value, ct);
            return Results.Ok(sessions);
        }).WithName("GetMySessions");

        users.MapDelete("/me/sessions/{sessionId:guid}", async (Guid sessionId, ICurrentUser currentUser, HttpContext ctx, IdentityService service, CancellationToken ct) =>
        {
            var res = await service.RevokeSessionAsync(currentUser.UserId!.Value, sessionId, ct);
            return res.IsSuccess ? Results.NoContent() : res.Error!.ToProblemHttpResult(ctx.TraceIdentifier);
        }).WithName("RevokeMySession");
    }
}
