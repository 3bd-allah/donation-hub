namespace DonationHub.Api.Shared;

public sealed record PagedQueryFilterViewModel(
    int? Page,
    int? PageSize,
    string? Search,
    Guid? CategoryId,
    string? Status,
    string? SortBy,
    bool Descending
    );
