namespace BuildingBlocks.Application.Paging;

/// <summary>
/// One page of a list plus the information a client needs to walk the pages.
/// The API never returns an unbounded list.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (TotalCount + PageSize - 1) / PageSize;
}

/// <summary>Paging rules live here, outside the generic record, so they apply to every list.</summary>
public static class Paging
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    /// <summary>Clamps client input: a page is at least 1 and a page size is between 1 and 100.</summary>
    public static (int Page, int PageSize) Normalize(int page, int pageSize)
    {
        var safePage = page < 1 ? 1 : page;
        var safePageSize = pageSize < 1 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        return (safePage, safePageSize);
    }

    public static PagedResult<T> From<T>(IEnumerable<T> source, int page, int pageSize)
    {
        var (safePage, safePageSize) = Normalize(page, pageSize);
        var all = source as IReadOnlyList<T> ?? source.ToList();

        return new PagedResult<T>(
            all.Skip((safePage - 1) * safePageSize).Take(safePageSize).ToList(),
            safePage,
            safePageSize,
            all.Count);
    }
}
