using Vyro.BuildingBlocks.Persistence;

namespace Vyro.Modules.Moderation.Domain;

public sealed class ContentReport : Entity
{
    public Guid ReporterUserId { get; set; }
    public string TargetType { get; set; } = "Video"; // Video | Comment | User
    public Guid TargetId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string Status { get; set; } = "Open"; // Open | Reviewed | Dismissed | Actioned
}

public sealed class ModerationAction : Entity
{
    public Guid ModeratorUserId { get; set; }
    public string TargetType { get; set; } = "Video";
    public Guid TargetId { get; set; }
    public string Action { get; set; } = string.Empty; // Restrict | Remove | Restore
    public string? Note { get; set; }
}
