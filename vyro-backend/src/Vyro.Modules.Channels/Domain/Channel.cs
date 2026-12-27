using Vyro.BuildingBlocks.Persistence;

namespace Vyro.Modules.Channels.Domain;

public sealed class Channel : Entity
{
    public Guid OwnerUserId { get; set; }
    public string Handle { get; set; } = string.Empty;
    public string NormalizedHandle { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? AvatarUrl { get; set; }
    public string? BannerUrl { get; set; }
    public long SubscriberCount { get; set; }
    public bool IsRestricted { get; set; }
    public bool IsDeleted { get; set; }
}
