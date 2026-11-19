namespace BuildingBlocks.Core.Pagination;

public interface IPageRequest
{
    int PageNumber { get; init; }
    int PageSize { get; init; }
    string? SortOrder { get; init; }
}

public interface IPageRequest<TFilter> : IPageRequest where TFilter : class
{
    TFilter? Filters { get; init; }
}