using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Vyro.BuildingBlocks.Abstractions.Contracts;
using Vyro.Modules.Channels.Infrastructure;
using Vyro.Modules.Engagement.Infrastructure;
using Vyro.Modules.Identity.Infrastructure;
using Vyro.Modules.Moderation.Infrastructure;
using Vyro.Modules.Uploads.Infrastructure;
using Vyro.Modules.Videos.Infrastructure;
using Xunit;

namespace Vyro.IntegrationTests;

public sealed class VyroApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbSuffix = Guid.NewGuid().ToString("N");
    private readonly string _tempMediaRoot = Path.Combine(Path.GetTempPath(), $"vyro-test-media-{Guid.NewGuid():N}");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            ReplaceDbContext<IdentityDbContext>(services, $"identity_{_dbSuffix}");
            ReplaceDbContext<ChannelsDbContext>(services, $"channels_{_dbSuffix}");
            ReplaceDbContext<VideosDbContext>(services, $"videos_{_dbSuffix}");
            ReplaceDbContext<UploadsDbContext>(services, $"uploads_{_dbSuffix}");
            ReplaceDbContext<EngagementDbContext>(services, $"engagement_{_dbSuffix}");
            ReplaceDbContext<ModerationDbContext>(services, $"moderation_{_dbSuffix}");

            services.Configure<MediaStorageOptions>(opts => { });
            services.RemoveAll<Vyro.BuildingBlocks.Security.JwtOptions>();
            services.PostConfigure<Vyro.BuildingBlocks.Security.JwtOptions>(opts => { });
            services.RemoveAll<Microsoft.Extensions.Options.IOptions<Vyro.BuildingBlocks.Security.JwtOptions>>();
            services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new Vyro.BuildingBlocks.Security.JwtOptions
            {
                Issuer = "vyro-api",
                Audience = "vyro-clients",
                SigningKey = "vyro-local-ephemeral-dev-key-do-not-use-in-prod-0123456789",
                AccessTokenLifetimeMinutes = 15,
                RefreshTokenLifetimeDays = 30
            }));
            services.RemoveAll<IMediaStorage>();
            services.AddSingleton<IMediaStorage>(new Vyro.BuildingBlocks.Persistence.LocalMediaStorage(
                Microsoft.Extensions.Options.Options.Create(new MediaStorageOptions
                {
                    Mode = "Local",
                    RootPath = _tempMediaRoot,
                    PublicBasePath = "/media"
                })));
        });
    }

    private static void ReplaceDbContext<TContext>(IServiceCollection services, string dbName)
        where TContext : DbContext
    {
        services.RemoveAll<DbContextOptions<TContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<TContext>>();
        services.AddDbContext<TContext>(o => o.UseInMemoryDatabase(dbName));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(_tempMediaRoot))
        {
            try { Directory.Delete(_tempMediaRoot, true); } catch { }
        }
    }
}

public sealed class ApiFoundationTests(VyroApiFactory factory) : IClassFixture<VyroApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static byte[] MakeMinimalMp4Bytes(int size = 64)
    {
        var bytes = new byte[size];
        // ISO BMFF ftyp box header
        bytes[3] = 0x18;
        bytes[4] = (byte)'f'; bytes[5] = (byte)'t'; bytes[6] = (byte)'y'; bytes[7] = (byte)'p';
        bytes[8] = (byte)'i'; bytes[9] = (byte)'s'; bytes[10] = (byte)'o'; bytes[11] = (byte)'m';
        return bytes;
    }

    [Fact]
    public async Task Health_ReturnsHealthyJsonAndEchoesCorrelationId()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/health");
        request.Headers.Add("X-Correlation-Id", "vyro-test-corr-123");

        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("vyro-test-corr-123", response.Headers.GetValues("X-Correlation-Id").Single());

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("healthy", doc.RootElement.GetProperty("status").GetString());
        Assert.True(doc.RootElement.GetProperty("adFree").GetBoolean());
    }

    [Fact]
    public async Task OpenApi_ContainsAllCoreApiPaths()
    {
        using var response = await _client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = doc.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/v1/health", out _));
        Assert.True(paths.TryGetProperty("/api/v1/auth/register", out _));
        Assert.True(paths.TryGetProperty("/api/v1/channels", out _));
        Assert.True(paths.TryGetProperty("/api/v1/uploads/sessions", out _));
        Assert.True(paths.TryGetProperty("/api/v1/recommendations/trending", out _));
        Assert.True(paths.TryGetProperty("/api/v1/moderation/reports", out _));
    }

    [Fact]
    public async Task ProtectedEndpoints_WithoutJwt_ReturnUnauthorized()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/v1/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/v1/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/v1/moderation/reports")).StatusCode);
    }

    [Fact]
    public async Task FullPlatformEndToEndFlow_Auth_Channels_Upload_Videos_Engagement_Moderation()
    {
        // 1. Register creator
        var creatorReg = await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email = "creator@vyro.app",
            username = "vyrocreator",
            password = "StrongPassword123!",
            displayName = "VYRO Creator",
            deviceName = "Pixel 6 Pro"
        });
        Assert.Equal(HttpStatusCode.Created, creatorReg.StatusCode);
        using var creatorDoc = JsonDocument.Parse(await creatorReg.Content.ReadAsStringAsync());
        var creatorAccess = creatorDoc.RootElement.GetProperty("accessToken").GetString()!;
        var creatorRefresh = creatorDoc.RootElement.GetProperty("refreshToken").GetString()!;

        // Duplicate registration returns 409 Conflict
        var dupReg = await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email = "creator@vyro.app",
            username = "othername",
            password = "StrongPassword123!",
            displayName = "Dup"
        });
        Assert.Equal(HttpStatusCode.Conflict, dupReg.StatusCode);

        // 2. Refresh rotation + reuse detection
        var rotRes = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = creatorRefresh });
        Assert.Equal(HttpStatusCode.OK, rotRes.StatusCode);
        using var rotDoc = JsonDocument.Parse(await rotRes.Content.ReadAsStringAsync());
        var rotatedAccess = rotDoc.RootElement.GetProperty("accessToken").GetString()!;
        var rotatedRefresh = rotDoc.RootElement.GetProperty("refreshToken").GetString()!;

        // Reusing old revoked refresh token triggers family revocation (401)
        var reuseRes = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = creatorRefresh });
        Assert.Equal(HttpStatusCode.Unauthorized, reuseRes.StatusCode);
        // Rotated sibling token in same family must now ALSO be revoked
        var siblingRes = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = rotatedRefresh });
        Assert.Equal(HttpStatusCode.Unauthorized, siblingRes.StatusCode);

        // Re-login cleanly
        var loginRes = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            emailOrUsername = "vyrocreator",
            password = "StrongPassword123!",
            deviceName = "Test Runner"
        });
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        using var loginDoc = JsonDocument.Parse(await loginRes.Content.ReadAsStringAsync());
        creatorAccess = loginDoc.RootElement.GetProperty("accessToken").GetString()!;

        // Register second user (viewer)
        var viewerReg = await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email = "viewer@vyro.app",
            username = "vyroviewer",
            password = "StrongPassword123!",
            displayName = "VYRO Viewer"
        });
        Assert.Equal(HttpStatusCode.Created, viewerReg.StatusCode);
        using var viewerDoc = JsonDocument.Parse(await viewerReg.Content.ReadAsStringAsync());
        var viewerAccess = viewerDoc.RootElement.GetProperty("accessToken").GetString()!;

        using var creatorClient = factory.CreateClient();
        creatorClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", creatorAccess);
        using var viewerClient = factory.CreateClient();
        viewerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", viewerAccess);

        // 3. Channels
        var chRes = await creatorClient.PostAsJsonAsync("/api/v1/channels", new
        {
            handle = "studio-vyro",
            name = "Studio VYRO",
            description = "Clean ad-free videos"
        });
        Assert.Equal(HttpStatusCode.Created, chRes.StatusCode);
        using var chDoc = JsonDocument.Parse(await chRes.Content.ReadAsStringAsync());
        var channelId = chDoc.RootElement.GetProperty("id").GetGuid();

        // Duplicate handle -> 409
        var dupCh = await viewerClient.PostAsJsonAsync("/api/v1/channels", new { handle = "studio-vyro", name = "Clone" });
        Assert.Equal(HttpStatusCode.Conflict, dupCh.StatusCode);

        // Non-owner edit -> 403
        var forbiddenEdit = await viewerClient.PatchAsJsonAsync($"/api/v1/channels/{channelId}", new { name = "Hacked" });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenEdit.StatusCode);

        // 4. Upload invalid file -> rejected cleanly
        var badInit = await creatorClient.PostAsJsonAsync("/api/v1/uploads/sessions", new
        {
            channelId, fileName = "bad.mp4", contentType = "video/mp4", sizeBytes = 32,
            title = "Bad File", category = "Tech", visibility = "Public"
        });
        Assert.Equal(HttpStatusCode.Created, badInit.StatusCode);
        using var badInitDoc = JsonDocument.Parse(await badInit.Content.ReadAsStringAsync());
        var badSessionId = badInitDoc.RootElement.GetProperty("sessionId").GetGuid();
        var badToken = badInitDoc.RootElement.GetProperty("uploadToken").GetString()!;

        using var badPartContent = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes("NOT A REAL VIDEO FILE AT ALL!!"));
        using var badPartReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/uploads/sessions/{badSessionId}/parts/1")
        {
            Content = badPartContent
        };
        badPartReq.Headers.Add("X-Upload-Token", badToken);
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(badPartReq)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await creatorClient.PostAsync($"/api/v1/uploads/sessions/{badSessionId}/complete", null)).StatusCode);

        // 5. Upload valid MP4 public video & private video
        var pubInit = await creatorClient.PostAsJsonAsync("/api/v1/uploads/sessions", new
        {
            channelId, fileName = "demo.mp4", contentType = "video/mp4", sizeBytes = 64,
            title = "Minimalist Design Tour", description = "Clean UI walkthrough",
            category = "Design", visibility = "Public", isShort = false, isDownloadable = true
        });
        Assert.Equal(HttpStatusCode.Created, pubInit.StatusCode);
        using var pubInitDoc = JsonDocument.Parse(await pubInit.Content.ReadAsStringAsync());
        var pubSessionId = pubInitDoc.RootElement.GetProperty("sessionId").GetGuid();
        var pubVideoId = pubInitDoc.RootElement.GetProperty("videoId").GetGuid();
        var pubToken = pubInitDoc.RootElement.GetProperty("uploadToken").GetString()!;

        using var pubPartReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/uploads/sessions/{pubSessionId}/parts/1")
        {
            Content = new ByteArrayContent(MakeMinimalMp4Bytes())
        };
        pubPartReq.Headers.Add("X-Upload-Token", pubToken);
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(pubPartReq)).StatusCode);

        var completeRes = await creatorClient.PostAsync($"/api/v1/uploads/sessions/{pubSessionId}/complete", null);
        Assert.Equal(HttpStatusCode.OK, completeRes.StatusCode);

        // Private video access control check
        var privInit = await creatorClient.PostAsJsonAsync("/api/v1/uploads/sessions", new
        {
            channelId, fileName = "secret.mp4", contentType = "video/mp4", sizeBytes = 64,
            title = "Secret Draft", category = "Tech", visibility = "Private"
        });
        using var privDoc = JsonDocument.Parse(await privInit.Content.ReadAsStringAsync());
        var privSessionId = privDoc.RootElement.GetProperty("sessionId").GetGuid();
        var privVideoId = privDoc.RootElement.GetProperty("videoId").GetGuid();
        var privToken = privDoc.RootElement.GetProperty("uploadToken").GetString()!;
        using var privPartReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/uploads/sessions/{privSessionId}/parts/1")
        {
            Content = new ByteArrayContent(MakeMinimalMp4Bytes())
        };
        privPartReq.Headers.Add("X-Upload-Token", privToken);
        await _client.SendAsync(privPartReq);
        await creatorClient.PostAsync($"/api/v1/uploads/sessions/{privSessionId}/complete", null);

        Assert.Equal(HttpStatusCode.Forbidden, (await viewerClient.GetAsync($"/api/v1/videos/{privVideoId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await creatorClient.GetAsync($"/api/v1/videos/{privVideoId}")).StatusCode);

        // 6. Discovery, Search, Trending, Views
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsync($"/api/v1/videos/{pubVideoId}/views", null)).StatusCode);
        var homeRes = await _client.GetStringAsync("/api/v1/recommendations/home");
        Assert.Contains("Minimalist Design Tour", homeRes);
        var trendingRes = await _client.GetStringAsync("/api/v1/recommendations/trending");
        Assert.Contains("rankingRule", trendingRes);
        Assert.Contains("Minimalist Design Tour", trendingRes);
        var searchRes = await _client.GetStringAsync("/api/v1/search?q=Minimalist");
        Assert.Contains("Minimalist Design Tour", searchRes);

        // 7. Engagement: idempotent like, comment + reply + ownership check, subscribe, watch later, watch progress
        Assert.Equal(HttpStatusCode.OK, (await viewerClient.PutAsJsonAsync($"/api/v1/reactions/videos/{pubVideoId}", new { value = "Like" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewerClient.PutAsJsonAsync($"/api/v1/reactions/videos/{pubVideoId}", new { value = "Like" })).StatusCode);
        using var vidDetail = JsonDocument.Parse(await _client.GetStringAsync($"/api/v1/videos/{pubVideoId}"));
        Assert.Equal(1, vidDetail.RootElement.GetProperty("likeCount").GetInt64());

        var commentRes = await viewerClient.PostAsJsonAsync("/api/v1/comments", new { videoId = pubVideoId, body = "Super clean!" });
        Assert.Equal(HttpStatusCode.Created, commentRes.StatusCode);
        using var commentDoc = JsonDocument.Parse(await commentRes.Content.ReadAsStringAsync());
        var commentId = commentDoc.RootElement.GetProperty("id").GetGuid();

        // Non-author cannot edit comment
        Assert.Equal(HttpStatusCode.Forbidden, (await creatorClient.PatchAsJsonAsync($"/api/v1/comments/{commentId}", new { body = "Nope" })).StatusCode);
        // Reply triggers notification for viewer
        Assert.Equal(HttpStatusCode.Created, (await creatorClient.PostAsJsonAsync("/api/v1/comments", new { videoId = pubVideoId, parentCommentId = commentId, body = "Thanks!" })).StatusCode);
        var viewerNotifs = await viewerClient.GetStringAsync("/api/v1/notifications");
        Assert.Contains("New reply to your comment", viewerNotifs);

        Assert.Equal(HttpStatusCode.OK, (await viewerClient.PutAsync($"/api/v1/subscriptions/{channelId}", null)).StatusCode);
        Assert.Contains("Minimalist Design Tour", await viewerClient.GetStringAsync("/api/v1/subscriptions/feed"));

        Assert.Equal(HttpStatusCode.OK, (await viewerClient.PostAsync($"/api/v1/playlists/watch-later/{pubVideoId}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewerClient.PutAsJsonAsync($"/api/v1/history/progress/{pubVideoId}", new { positionSeconds = 42, durationSeconds = 180 })).StatusCode);
        Assert.Contains("Minimalist Design Tour", await viewerClient.GetStringAsync("/api/v1/history/continue-watching"));

        // 8. Moderation: standard user can report, cannot list all reports (403)
        var repRes = await viewerClient.PostAsJsonAsync("/api/v1/moderation/reports", new { targetType = "Video", targetId = pubVideoId, reason = "Spam" });
        Assert.Equal(HttpStatusCode.Created, repRes.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewerClient.GetAsync("/api/v1/moderation/reports")).StatusCode);
    }
}
