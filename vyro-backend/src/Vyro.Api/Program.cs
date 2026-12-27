using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.IdentityModel.Tokens;
using Vyro.Api.Middleware;
using Vyro.BuildingBlocks.Abstractions;
using Vyro.BuildingBlocks.Abstractions.Contracts;
using Vyro.BuildingBlocks.Observability;
using Vyro.BuildingBlocks.Persistence;
using Vyro.BuildingBlocks.Security;
using Vyro.Modules.Channels;
using Vyro.Modules.Channels.Infrastructure;
using Vyro.Modules.Engagement;
using Vyro.Modules.Engagement.Infrastructure;
using Vyro.Modules.Identity;
using Vyro.Modules.Identity.Infrastructure;
using Vyro.Modules.Moderation;
using Vyro.Modules.Moderation.Infrastructure;
using Vyro.Modules.Uploads;
using Vyro.Modules.Uploads.Infrastructure;
using Vyro.Modules.Videos;
using Vyro.Modules.Videos.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.ConfigureVyroLogging();

// Configuration & validation
builder.Services.Configure<DatabaseOptions>(builder.Configuration.GetSection(DatabaseOptions.SectionName));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<MediaStorageOptions>(builder.Configuration.GetSection(MediaStorageOptions.SectionName));

// Trust reverse-proxy forwarded headers from Caddy / Cloudflare Tunnel
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwtOptions.SigningKey) || jwtOptions.SigningKey.Length < JwtOptions.MinimumSigningKeyLength)
{
    if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"))
    {
        throw new InvalidOperationException(
            $"Jwt:SigningKey must be configured with at least {JwtOptions.MinimumSigningKeyLength} characters outside Development.");
    }
}

// Building block services
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddSingleton<IMediaStorage, LocalMediaStorage>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

// Error handling & OpenAPI
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

// Rate limiting
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddFixedWindowLimiter("api-default", limiter =>
    {
        limiter.PermitLimit = builder.Environment.IsEnvironment("Testing") ? 1000 : 120;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });

    options.AddFixedWindowLimiter("auth-strict", limiter =>
    {
        limiter.PermitLimit = builder.Environment.IsEnvironment("Testing") ? 500 : 20;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
});

// Authentication & Authorization
var effectiveSigningKey = string.IsNullOrWhiteSpace(jwtOptions.SigningKey)
    ? "vyro-local-ephemeral-dev-key-do-not-use-in-prod-0123456789"
    : jwtOptions.SigningKey;

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(effectiveSigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("RequireAuthenticatedUser", policy => policy.RequireAuthenticatedUser())
    .AddPolicy("RequireModerator", policy => policy.RequireRole("Moderator", "Admin"));

// Register modular monolith modules
IVyroModule[] modules =
[
    new IdentityModule(),
    new ChannelsModule(),
    new VideosModule(),
    new UploadsModule(),
    new EngagementModule(),
    new ModerationModule()
];

foreach (var module in modules)
{
    module.RegisterServices(builder.Services, builder.Configuration);
}

var app = builder.Build();

// Initialize databases idempotently outside Testing (where EF InMemory is injected per test factory)
if (!app.Environment.IsEnvironment("Testing"))
{
    await InitializeModuleDatabasesAsync(app.Services, app.Configuration);
}

app.UseForwardedHeaders();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi("/openapi/{documentName}.json");

// Range-enabled local media streaming endpoint for HLS (.m3u8, .ts), MP4, and thumbnails
var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".m3u8"] = "application/vnd.apple.mpegurl";
contentTypeProvider.Mappings[".ts"] = "video/mp2t";
contentTypeProvider.Mappings[".m4s"] = "video/iso.segment";
contentTypeProvider.Mappings[".webp"] = "image/webp";

app.MapGet("/media/{*relativePath}", (string relativePath, IMediaStorage storage) =>
{
    var root = storage.GetStorageRoot();
    var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
    var fullPath = Path.GetFullPath(Path.Combine(root, normalized));
    if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
    {
        return Results.NotFound();
    }

    if (!contentTypeProvider.TryGetContentType(fullPath, out var mime))
    {
        mime = "application/octet-stream";
    }

    return Results.File(fullPath, mime, enableRangeProcessing: true);
}).AllowAnonymous().WithTags("Media");

// Health endpoints
var healthGroup = app.MapGroup("/api/v1/health").WithTags("Health");

healthGroup.MapGet("/", (IClock clock, IHostEnvironment env) => Results.Ok(new
{
    status = "healthy",
    service = "vyro-api",
    version = "1.0.0",
    environment = env.EnvironmentName,
    adFree = true,
    timestampUtc = clock.UtcNow
})).AllowAnonymous().WithName("GetHealth");

healthGroup.MapGet("/live", () => Results.Ok(new { status = "live" }))
    .AllowAnonymous().WithName("GetLiveness");

healthGroup.MapGet("/ready", (IClock clock) => Results.Ok(new
{
    status = "ready",
    modules = modules.Select(m => m.Name).ToArray(),
    timestampUtc = clock.UtcNow
})).AllowAnonymous().WithName("GetReadiness");

// Map module endpoints
foreach (var module in modules)
{
    module.MapEndpoints(app);
}

app.Run();

static async Task InitializeModuleDatabasesAsync(IServiceProvider services, IConfiguration configuration)
{
    var dbOpts = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>();
    var connStr = dbOpts?.ConnectionString ?? configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
    if (string.IsNullOrWhiteSpace(connStr))
    {
        return;
    }

    var isSqlite = string.Equals(dbOpts?.Provider, "Sqlite", StringComparison.OrdinalIgnoreCase)
        || connStr.TrimStart().StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase);

    if (isSqlite)
    {
        var dataSource = connStr.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Trim())
            .FirstOrDefault(p => p.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
            ?.Substring("Data Source=".Length)
            .Trim();
        if (!string.IsNullOrWhiteSpace(dataSource) && dataSource != ":memory:")
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(dataSource));
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }
    }

    using var scope = services.CreateScope();
    var contexts = new (DbContext Context, string Schema, string SentinelTable)[]
    {
        (scope.ServiceProvider.GetRequiredService<IdentityDbContext>(), IdentityDbContext.SchemaName, "users"),
        (scope.ServiceProvider.GetRequiredService<ChannelsDbContext>(), ChannelsDbContext.SchemaName, "channels"),
        (scope.ServiceProvider.GetRequiredService<VideosDbContext>(), VideosDbContext.SchemaName, "videos"),
        (scope.ServiceProvider.GetRequiredService<UploadsDbContext>(), UploadsDbContext.SchemaName, "upload_sessions"),
        (scope.ServiceProvider.GetRequiredService<EngagementDbContext>(), EngagementDbContext.SchemaName, "playlists"),
        (scope.ServiceProvider.GetRequiredService<ModerationDbContext>(), ModerationDbContext.SchemaName, "content_reports")
    };

    var first = contexts[0].Context;
    await first.Database.EnsureCreatedAsync();

    foreach (var (context, schema, sentinelTable) in contexts)
    {
        var exists = await TableExistsAsync(context, schema, sentinelTable, isSqlite);
        if (!exists)
        {
            if (!isSqlite)
            {
                await context.Database.ExecuteSqlRawAsync($"CREATE SCHEMA IF NOT EXISTS \"{schema}\";");
            }

            var creator = context.GetService<IRelationalDatabaseCreator>();
            await creator.CreateTablesAsync();
        }
    }
}

static async Task<bool> TableExistsAsync(DbContext context, string schema, string tableName, bool isSqlite)
{
    var conn = context.Database.GetDbConnection();
    var opened = false;
    if (conn.State != System.Data.ConnectionState.Open)
    {
        await conn.OpenAsync();
        opened = true;
    }

    try
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = isSqlite
            ? $"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '{tableName}';"
            : $"SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = '{schema}' AND table_name = '{tableName}';";
        var result = Convert.ToInt64(await cmd.ExecuteScalarAsync());
        return result > 0;
    }
    finally
    {
        if (opened)
        {
            await conn.CloseAsync();
        }
    }
}

public partial class Program;
