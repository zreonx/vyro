using System.Diagnostics;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Vyro.BuildingBlocks.Abstractions;
using Vyro.BuildingBlocks.Abstractions.Contracts;
using Vyro.Modules.Uploads.Domain;

namespace Vyro.Modules.Uploads.Infrastructure;

public sealed record TranscodeResult(
    int? DurationSeconds,
    string? ThumbnailUrl,
    string? HlsManifestUrl,
    string? DirectMediaUrl,
    IReadOnlyList<VideoVariantContract> Variants);

public static class VideoContainerValidator
{
    public static bool IsSupportedVideoHeader(ReadOnlySpan<byte> header)
    {
        if (header.Length < 12) return false;

        // MP4 / MOV / M4V ISO BMFF: bytes 4..8 == "ftyp"
        if (header[4] == 'f' && header[5] == 't' && header[6] == 'y' && header[7] == 'p')
            return true;

        // WebM / MKV EBML header: 1A 45 DF A3
        if (header[0] == 0x1A && header[1] == 0x45 && header[2] == 0xDF && header[3] == 0xA3)
            return true;

        // MPEG-TS sync byte 0x47
        if (header[0] == 0x47)
            return true;

        return false;
    }
}

public sealed class FfmpegVideoTranscoder(
    IMediaStorage mediaStorage,
    ILogger<FfmpegVideoTranscoder> logger)
{
    public async Task<TranscodeResult> ProcessAsync(Guid videoId, string sourceObjectKey, CancellationToken ct)
    {
        var storageRoot = mediaStorage.GetStorageRoot();
        var sourceFullPath = Path.GetFullPath(Path.Combine(storageRoot, sourceObjectKey.Replace('/', Path.DirectorySeparatorChar)));
        var videoRelDir = Path.Combine("videos", videoId.ToString("N"));
        var videoFullDir = Path.Combine(storageRoot, videoRelDir);
        Directory.CreateDirectory(videoFullDir);

        // Always copy a direct streamable fallback so playback works smoothly even without FFmpeg installed locally
        var ext = Path.GetExtension(sourceFullPath);
        if (string.IsNullOrWhiteSpace(ext)) ext = ".mp4";
        var directRelPath = $"videos/{videoId:N}/source{ext}";
        await using (var src = File.OpenRead(sourceFullPath))
        {
            await mediaStorage.SaveProcessedFileAsync(directRelPath, src, ct);
        }
        var directUrl = mediaStorage.GetPublicUrl(directRelPath);

        if (!IsToolAvailable("ffmpeg"))
        {
            logger.LogWarning("FFmpeg not found on PATH; publishing video {VideoId} with direct stream fallback.", videoId);
            return new TranscodeResult(
                DurationSeconds: null,
                ThumbnailUrl: null,
                HlsManifestUrl: null,
                DirectMediaUrl: directUrl,
                Variants: []);
        }

        // Generate thumbnail at 1s (best effort)
        string? thumbUrl = null;
        var thumbPath = Path.Combine(videoFullDir, "thumb.jpg");
        var thumbExit = await RunProcessAsync("ffmpeg",
            $"-y -ss 00:00:01 -i \"{sourceFullPath}\" -frames:v 1 -q:v 3 \"{thumbPath}\"", ct);
        if (thumbExit == 0 && File.Exists(thumbPath))
        {
            thumbUrl = mediaStorage.GetPublicUrl($"videos/{videoId:N}/thumb.jpg");
        }

        // Transcode single-ladder adaptive HLS (no upscaling)
        var (height, duration) = await ProbeVideoAsync(sourceFullPath, ct);
        var targets = new[]
        {
            (Name: "360p", H: 360, Bitrate: 800),
            (Name: "480p", H: 480, Bitrate: 1400),
            (Name: "720p", H: 720, Bitrate: 2800),
            (Name: "1080p", H: 1080, Bitrate: 5000)
        }.Where(t => height <= 0 || t.H <= height).ToList();

        if (targets.Count == 0)
            targets.Add(("360p", 360, 800));

        var variants = new List<VideoVariantContract>();
        var masterLines = new List<string> { "#EXTM3U", "#EXT-X-VERSION:3" };

        foreach (var target in targets)
        {
            var variantDir = Path.Combine(videoFullDir, target.Name);
            Directory.CreateDirectory(variantDir);
            var playlist = Path.Combine(variantDir, "index.m3u8");
            var args = $"-y -i \"{sourceFullPath}\" -vf \"scale=-2:{target.H}\" -c:v libx264 -b:v {target.Bitrate}k -c:a aac -b:a 128k -hls_time 4 -hls_list_size 0 -f hls \"{playlist}\"";
            var exit = await RunProcessAsync("ffmpeg", args, ct);
            if (exit == 0 && File.Exists(playlist))
            {
                var relPlaylist = $"videos/{videoId:N}/{target.Name}/index.m3u8";
                variants.Add(new VideoVariantContract(target.Name, target.Bitrate, mediaStorage.GetPublicUrl(relPlaylist)));
                masterLines.Add($"#EXT-X-STREAM-INF:BANDWIDTH={target.Bitrate * 1000},RESOLUTION={(target.H * 16 / 9)}x{target.H}");
                masterLines.Add($"{target.Name}/index.m3u8");
            }
        }

        string? hlsUrl = null;
        if (variants.Count > 0)
        {
            var masterPath = Path.Combine(videoFullDir, "master.m3u8");
            await File.WriteAllLinesAsync(masterPath, masterLines, ct);
            hlsUrl = mediaStorage.GetPublicUrl($"videos/{videoId:N}/master.m3u8");
        }

        return new TranscodeResult(duration, thumbUrl, hlsUrl, directUrl, variants);
    }

    private static bool IsToolAvailable(string tool)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(tool, "-version")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (p is null) return false;
            p.WaitForExit(3000);
            return p.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<(int Height, int? DurationSeconds)> ProbeVideoAsync(string path, CancellationToken ct)
    {
        try
        {
            using var p = new Process
            {
                StartInfo = new ProcessStartInfo("ffprobe",
                    $"-v error -select_streams v:0 -show_entries stream=height:format=duration -of default=noprint_wrappers=1:nokey=1 \"{path}\"")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            p.Start();
            var output = await p.StandardOutput.ReadToEndAsync(ct);
            await p.WaitForExitAsync(ct);
            var lines = output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
            int h = lines.Length > 0 && int.TryParse(lines[0], out var parsedH) ? parsedH : 0;
            int? dur = lines.Length > 1 && double.TryParse(lines[1], out var parsedD) ? (int)Math.Round(parsedD) : null;
            return (h, dur);
        }
        catch
        {
            return (0, null);
        }
    }

    private static async Task<int> RunProcessAsync(string fileName, string args, CancellationToken ct)
    {
        using var p = Process.Start(new ProcessStartInfo(fileName, args)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        });
        if (p is null) return -1;
        await p.WaitForExitAsync(ct);
        return p.ExitCode;
    }
}

public sealed class UploadJobQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();

    public ValueTask EnqueueAsync(Guid jobId, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(jobId, ct);

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken ct) =>
        _channel.Reader.ReadAllAsync(ct);
}

public sealed class VideoProcessingWorker(
    UploadJobQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<VideoProcessingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var jobId in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessJobAsync(jobId, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing video job {JobId}", jobId);
            }
        }
    }

    public async Task ProcessJobAsync(Guid jobId, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UploadsDbContext>();
        var transcoder = scope.ServiceProvider.GetRequiredService<FfmpegVideoTranscoder>();
        var videoLookup = scope.ServiceProvider.GetRequiredService<IVideoLookup>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();

        var job = await db.Jobs.FirstOrDefaultAsync(j => j.Id == jobId, ct);
        if (job is null) return;

        var session = await db.Sessions.FirstOrDefaultAsync(s => s.Id == job.UploadSessionId, ct);
        job.Status = "Processing";
        await db.SaveChangesAsync(ct);

        try
        {
            var result = await transcoder.ProcessAsync(job.VideoId, job.SourceObjectKey, ct);
            await videoLookup.MarkVideoReadyAsync(
                job.VideoId,
                result.DurationSeconds,
                result.ThumbnailUrl,
                result.HlsManifestUrl,
                result.DirectMediaUrl,
                result.Variants,
                ct);

            job.Status = "Completed";
            job.CompletedAtUtc = clock.UtcNow;
            if (session is not null) session.Status = UploadSessionStatus.Completed;
        }
        catch (Exception ex)
        {
            job.Status = "Failed";
            job.ErrorMessage = ex.Message;
            if (session is not null)
            {
                session.Status = UploadSessionStatus.Failed;
                session.FailureReason = ex.Message;
            }
            await videoLookup.MarkVideoFailedAsync(job.VideoId, ct);
        }

        await db.SaveChangesAsync(ct);
    }
}
