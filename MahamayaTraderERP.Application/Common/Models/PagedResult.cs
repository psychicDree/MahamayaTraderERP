namespace MahamayaTraderERP.Application.Common.Models;

/// <summary>A single page of results together with paging metadata.</summary>
/// <typeparam name="T">The type of the items in the page.</typeparam>
/// <param name="Items">The items on the current page.</param>
/// <param name="PageNumber">The 1-based page number.</param>
/// <param name="PageSize">The maximum number of items per page.</param>
/// <param name="TotalCount">The total number of items across all pages.</param>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int PageNumber,
    int PageSize,
    int TotalCount)
{
    /// <summary>Gets the total number of pages.</summary>
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;

    /// <summary>Gets a value indicating whether a previous page exists.</summary>
    public bool HasPreviousPage => PageNumber > 1;

    /// <summary>Gets a value indicating whether a subsequent page exists.</summary>
    public bool HasNextPage => PageNumber < TotalPages;
}
