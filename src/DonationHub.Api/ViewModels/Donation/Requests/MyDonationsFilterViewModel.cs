namespace DonationHub.Api.ViewModels.Donation.Requests;

public sealed record MyDonationsFilterViewModel(
    int? Page,
    int? PageSize,
    string? Status,
    string? SortBy,
    bool Descending);
