namespace Vyro.BuildingBlocks.Abstractions;

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    string? NextCursor,
    bool HasMore,
    int PageSize)
{
    public static PagedResponse<T> Empty(int pageSize = 20) =>
        new(Array.Empty<T>(), null, false, pageSize);
}
