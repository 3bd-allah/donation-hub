namespace DonationHub.Application.Shared.Paged;

public sealed class PagedResult<T>
{
    public const int DefaultPageNumber = 1;
    public const int MinPageSize = 20;
    public const int MaxPageSize = 50;

    public IReadOnlyList<T> Items { get; set; } = [];

    private int _pageNumber = DefaultPageNumber;
    public int? PageNumber
    {
        get => _pageNumber;
        init
        {
            if (value is null)
                _pageNumber = DefaultPageNumber;
            else if (value < DefaultPageNumber)
                _pageNumber = DefaultPageNumber;
            else
                _pageNumber = value.Value;
        }
    }

    private int _pageSize = MinPageSize;
    public int? PageSize { 
        get => _pageSize;
        init 
        {
            if (value is null)
                _pageSize = MinPageSize;
            else
            _pageSize = Math.Clamp(value.Value, MinPageSize, MaxPageSize); 
        }  
    }

    public int TotalCount { get; init; }

    public int TotalPages =>
        (int)Math.Ceiling(TotalCount / (double)PageSize!);

    public bool HasPreviousPage => PageNumber > 1;

    public bool HasNextPage => PageNumber < TotalPages;

}
