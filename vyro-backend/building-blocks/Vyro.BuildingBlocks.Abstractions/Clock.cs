namespace Vyro.BuildingBlocks.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

public interface IDomainEvent
{
    DateTimeOffset OccurredAtUtc { get; }
}
