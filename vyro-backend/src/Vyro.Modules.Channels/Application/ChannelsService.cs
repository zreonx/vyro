using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Vyro.BuildingBlocks.Abstractions;
using Vyro.BuildingBlocks.Abstractions.Contracts;
using Vyro.Modules.Channels.Domain;
using Vyro.Modules.Channels.Infrastructure;

namespace Vyro.Modules.Channels.Application;

public sealed record CreateChannelRequest(string Handle, string Name, string? Description = null, string? AvatarUrl = null, string? BannerUrl = null);
public sealed record UpdateChannelRequest(string? Name, string? Description, string? AvatarUrl, string? BannerUrl);

public sealed record ChannelDto(
    Guid Id,
    Guid OwnerUserId,
    string Handle,
    string Name,
    string? Description,
    string? AvatarUrl,
    string? BannerUrl,
    long SubscriberCount,
    DateTimeOffset CreatedAtUtc);

public sealed partial class ChannelsService(ChannelsDbContext db) : IChannelLookup
{
    [GeneratedRegex(@"^[a-zA-Z0-9._-]{3,30}$")]
    private static partial Regex HandleRegex();

    public async Task<Result<ChannelDto>> CreateAsync(Guid ownerUserId, CreateChannelRequest req, CancellationToken ct)
    {
        var handle = req.Handle?.Trim().TrimStart('@') ?? string.Empty;
        var name = req.Name?.Trim() ?? string.Empty;

        if (!HandleRegex().IsMatch(handle))
            return Result.Failure<ChannelDto>(Error.Validation("channel.invalid_handle", "Handle must be 3-30 chars (letters, digits, ., _, -)."));
        if (name.Length is < 2 or > 100)
            return Result.Failure<ChannelDto>(Error.Validation("channel.invalid_name", "Channel name must be 2-100 characters."));

        var norm = handle.ToUpperInvariant();
        if (await db.Channels.AnyAsync(c => c.NormalizedHandle == norm, ct))
            return Result.Failure<ChannelDto>(Error.Conflict("channel.handle_taken", "This channel handle is already taken."));

        var channel = new Channel
        {
            OwnerUserId = ownerUserId,
            Handle = handle,
            NormalizedHandle = norm,
            Name = name,
            Description = req.Description?.Trim(),
            AvatarUrl = req.AvatarUrl?.Trim(),
            BannerUrl = req.BannerUrl?.Trim()
        };

        db.Channels.Add(channel);
        await db.SaveChangesAsync(ct);
        return Result.Success(ToDto(channel));
    }

    public async Task<Result<ChannelDto>> GetByHandleAsync(string handle, CancellationToken ct)
    {
        var norm = handle.Trim().TrimStart('@').ToUpperInvariant();
        var channel = await db.Channels.AsNoTracking()
            .FirstOrDefaultAsync(c => c.NormalizedHandle == norm && !c.IsDeleted, ct);
        return channel is null
            ? Result.Failure<ChannelDto>(Error.NotFound("channel.not_found", "Channel not found."))
            : Result.Success(ToDto(channel));
    }

    public async Task<Result<ChannelDto>> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var channel = await db.Channels.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted, ct);
        return channel is null
            ? Result.Failure<ChannelDto>(Error.NotFound("channel.not_found", "Channel not found."))
            : Result.Success(ToDto(channel));
    }

    public async Task<IReadOnlyList<ChannelDto>> GetMineAsync(Guid ownerUserId, CancellationToken ct)
    {
        return await db.Channels.AsNoTracking()
            .Where(c => c.OwnerUserId == ownerUserId && !c.IsDeleted)
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(c => ToDto(c))
            .ToListAsync(ct);
    }

    public async Task<Result<ChannelDto>> UpdateAsync(Guid channelId, Guid actorUserId, UpdateChannelRequest req, CancellationToken ct)
    {
        var channel = await db.Channels.FirstOrDefaultAsync(c => c.Id == channelId && !c.IsDeleted, ct);
        if (channel is null)
            return Result.Failure<ChannelDto>(Error.NotFound("channel.not_found", "Channel not found."));
        if (channel.OwnerUserId != actorUserId)
            return Result.Failure<ChannelDto>(Error.Forbidden("channel.forbidden", "You do not own this channel."));

        if (req.Name is not null)
        {
            var n = req.Name.Trim();
            if (n.Length is < 2 or > 100)
                return Result.Failure<ChannelDto>(Error.Validation("channel.invalid_name", "Channel name must be 2-100 characters."));
            channel.Name = n;
        }

        if (req.Description is not null) channel.Description = req.Description.Trim();
        if (req.AvatarUrl is not null) channel.AvatarUrl = req.AvatarUrl.Trim();
        if (req.BannerUrl is not null) channel.BannerUrl = req.BannerUrl.Trim();

        await db.SaveChangesAsync(ct);
        return Result.Success(ToDto(channel));
    }

    public async Task<ChannelSummaryContract?> GetChannelSummaryAsync(Guid channelId, CancellationToken ct = default)
    {
        return await db.Channels.AsNoTracking()
            .Where(c => c.Id == channelId && !c.IsDeleted)
            .Select(c => new ChannelSummaryContract(c.Id, c.OwnerUserId, c.Handle, c.Name, c.AvatarUrl, c.SubscriberCount))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<ChannelSummaryContract?> GetChannelByHandleAsync(string handle, CancellationToken ct = default)
    {
        var norm = handle.Trim().TrimStart('@').ToUpperInvariant();
        return await db.Channels.AsNoTracking()
            .Where(c => c.NormalizedHandle == norm && !c.IsDeleted)
            .Select(c => new ChannelSummaryContract(c.Id, c.OwnerUserId, c.Handle, c.Name, c.AvatarUrl, c.SubscriberCount))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<bool> IsChannelOwnerAsync(Guid channelId, Guid userId, CancellationToken ct = default)
    {
        return await db.Channels.AsNoTracking()
            .AnyAsync(c => c.Id == channelId && c.OwnerUserId == userId && !c.IsDeleted, ct);
    }

    public async Task AdjustSubscriberCountAsync(Guid channelId, int delta, CancellationToken ct = default)
    {
        var channel = await db.Channels.FirstOrDefaultAsync(c => c.Id == channelId, ct);
        if (channel is null) return;
        channel.SubscriberCount = Math.Max(0, channel.SubscriberCount + delta);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ChannelSummaryContract>> SearchChannelsAsync(string query, int limit, CancellationToken ct = default)
    {
        var term = query.Trim().ToUpperInvariant();
        return await db.Channels.AsNoTracking()
            .Where(c => !c.IsDeleted && !c.IsRestricted &&
                        (c.NormalizedHandle.Contains(term) || c.Name.ToUpper().Contains(term)))
            .OrderByDescending(c => c.SubscriberCount)
            .Take(limit)
            .Select(c => new ChannelSummaryContract(c.Id, c.OwnerUserId, c.Handle, c.Name, c.AvatarUrl, c.SubscriberCount))
            .ToListAsync(ct);
    }

    private static ChannelDto ToDto(Channel c) => new(
        c.Id, c.OwnerUserId, c.Handle, c.Name, c.Description, c.AvatarUrl, c.BannerUrl, c.SubscriberCount, c.CreatedAtUtc);
}
