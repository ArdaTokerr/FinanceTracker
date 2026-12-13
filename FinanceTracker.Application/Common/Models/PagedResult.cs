namespace FinanceTracker.Application.Common.Models;

public record PagedResult<T>(List<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;

    // Entity listesini DTO listesine çevirirken sayfa bilgilerini korur
    public PagedResult<TOut> Map<TOut>(Func<T, TOut> mapper) =>
        new(Items.Select(mapper).ToList(), Page, PageSize, TotalCount);
}