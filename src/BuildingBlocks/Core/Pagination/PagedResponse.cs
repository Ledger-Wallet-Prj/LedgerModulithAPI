namespace BuildingBlocks.Core.Pagination;

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int PageNumber, int PageSize)
    : IPageResponse<T> where T : class
{
    public int CurrentPageSize => Items.Count;

    // 1-based item index. Zero when the page has no items.
    public int CurrentStartIndex => CurrentPageSize == 0 ? 0 : ((PageNumber - 1) * PageSize) + 1;

    // 1-based item index of the last item.
    public int CurrentEndIndex => CurrentPageSize == 0 ? 0 : CurrentStartIndex + CurrentPageSize - 1;

    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPrevious => PageNumber > 1;

    public bool HasNext => PageNumber < TotalPages;
}