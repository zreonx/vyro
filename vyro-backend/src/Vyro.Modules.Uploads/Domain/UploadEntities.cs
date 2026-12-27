using Vyro.BuildingBlocks.Persistence;

namespace Vyro.Modules.Uploads.Domain;

public enum UploadSessionStatus
{
    Initiated = 0,
    Uploading = 1,
    Processing = 2,
    Completed = 3,
    Failed = 4,
    Cancelled = 5
}

public sealed class UploadSession : Entity
{
    public Guid VideoId { get; set; }
    public Guid ChannelId { get; set; }
    public Guid OwnerUserId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long ExpectedSizeBytes { get; set; }
    public int ChunkSizeBytes { get; set; } = 1024 * 1024;
    public UploadSessionStatus Status { get; set; } = UploadSessionStatus.Initiated;
    public string? AssembledObjectKey { get; set; }
    public string? FailureReason { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }

    public ICollection<UploadPart> Parts { get; set; } = new List<UploadPart>();
}

public sealed class UploadPart : Entity
{
    public Guid UploadSessionId { get; set; }
    public UploadSession? UploadSession { get; set; }
    public int PartNumber { get; set; }
    public long SizeBytes { get; set; }
    public string StorageKey { get; set; } = string.Empty;
}

public sealed class VideoProcessingJob : Entity
{
    public Guid UploadSessionId { get; set; }
    public Guid VideoId { get; set; }
    public string SourceObjectKey { get; set; } = string.Empty;
    public string Status { get; set; } = "Queued";
    public string? ErrorMessage { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
}
