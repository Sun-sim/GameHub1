namespace GameHub.DTOs;

public class PagedResult<T>
{
    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }

    public List<T> Items { get; set; } = new();
    public PagedResult(int totalCount, int page,
                   int pageSize, List<T> items)
    {
        TotalCount = totalCount;
        Page = page;
        PageSize = pageSize;
        Items = items;

        TotalPages = (int)Math.Ceiling(
            totalCount / (double)pageSize);
    }
}