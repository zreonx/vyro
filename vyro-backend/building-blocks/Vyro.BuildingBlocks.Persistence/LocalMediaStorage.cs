using Microsoft.Extensions.Options;
using Vyro.BuildingBlocks.Abstractions.Contracts;

namespace Vyro.BuildingBlocks.Persistence;

public sealed class LocalMediaStorage : IMediaStorage
{
    private readonly string _rootPath;
    private readonly string _publicBasePath;

    public LocalMediaStorage(IOptions<MediaStorageOptions> options)
    {
        var opts = options.Value;
        _rootPath = Path.GetFullPath(
            string.IsNullOrWhiteSpace(opts.RootPath) ? "media-storage" : opts.RootPath);
        _publicBasePath = opts.PublicBasePath.TrimEnd('/');
        Directory.CreateDirectory(_rootPath);
    }

    public string GetStorageRoot() => _rootPath;

    public string GetPublicUrl(string relativePath)
    {
        var normalized = relativePath.Replace('\\', '/').TrimStart('/');
        return $"{_publicBasePath}/{normalized}";
    }

    public async Task<string> SavePartAsync(Guid sessionId, int partNumber, Stream content, CancellationToken ct = default)
    {
        var rel = Path.Combine("uploads", sessionId.ToString("N"), $"part_{partNumber:D6}.bin");
        var full = ResolveSafePath(rel);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);

        await using var fs = new FileStream(full, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(fs, ct);
        return rel.Replace('\\', '/');
    }

    public async Task<string> AssemblePartsAsync(
        Guid sessionId,
        string targetFileName,
        IReadOnlyList<int> orderedPartNumbers,
        CancellationToken ct = default)
    {
        var safeFileName = Path.GetFileName(targetFileName);
        var rel = Path.Combine("uploads", sessionId.ToString("N"), safeFileName);
        var targetFull = ResolveSafePath(rel);
        Directory.CreateDirectory(Path.GetDirectoryName(targetFull)!);

        await using (var target = new FileStream(targetFull, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            foreach (var partNum in orderedPartNumbers.OrderBy(n => n))
            {
                var partRel = Path.Combine("uploads", sessionId.ToString("N"), $"part_{partNum:D6}.bin");
                var partFull = ResolveSafePath(partRel);
                if (!File.Exists(partFull))
                {
                    throw new FileNotFoundException($"Missing upload part {partNum}.", partRel);
                }

                await using var source = new FileStream(partFull, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
                await source.CopyToAsync(target, ct);
            }
        }

        // Remove temporary part chunks after assembly
        foreach (var partNum in orderedPartNumbers)
        {
            var partFull = ResolveSafePath(Path.Combine("uploads", sessionId.ToString("N"), $"part_{partNum:D6}.bin"));
            if (File.Exists(partFull))
            {
                File.Delete(partFull);
            }
        }

        return rel.Replace('\\', '/');
    }

    public async Task<string> SaveProcessedFileAsync(string relativePath, Stream content, CancellationToken ct = default)
    {
        var full = ResolveSafePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);

        await using var fs = new FileStream(full, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(fs, ct);
        return relativePath.Replace('\\', '/');
    }

    public Task<Stream?> OpenReadAsync(string relativePath, CancellationToken ct = default)
    {
        var full = ResolveSafePath(relativePath);
        if (!File.Exists(full))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult<Stream?>(stream);
    }

    public Task DeletePrefixAsync(string relativePrefix, CancellationToken ct = default)
    {
        var full = ResolveSafePath(relativePrefix);
        if (Directory.Exists(full))
        {
            Directory.Delete(full, recursive: true);
        }
        else if (File.Exists(full))
        {
            File.Delete(full);
        }

        return Task.CompletedTask;
    }

    private string ResolveSafePath(string relativePath)
    {
        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
        var combined = Path.GetFullPath(Path.Combine(_rootPath, normalized));
        if (!combined.StartsWith(_rootPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Path traversal attempt rejected.");
        }

        return combined;
    }
}
