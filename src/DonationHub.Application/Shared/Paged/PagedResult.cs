namespace DonationHub.Application.Shared.Paged;

public sealed class PagedResult<T>
{

    public IReadOnlyList<T> Items { get; set; } = [];

    private int _pageNumber = 1;
    public int? PageNumber
    {
        get => _pageNumber;
        init
        {
            if (value is null)
                _pageNumber = 1;
            else if (value < 1)
                _pageNumber = 1;
            else
                _pageNumber = value.Value;
        }
    }

    private int _pageSize = 20;
    public int? PageSize { 
        get => _pageSize;
        init 
        {
            if (value is null)
                _pageSize = 20;
            else
            _pageSize = Math.Clamp(value.Value, 20, 50); 
        }  
    }

    public int TotalCount { get; init; }

    public int TotalPages =>
        (int)Math.Ceiling(TotalCount / (double)PageSize!);

    public bool HasPreviousPage => PageNumber > 1;

    public bool HasNextPage => PageNumber < TotalPages;

}
