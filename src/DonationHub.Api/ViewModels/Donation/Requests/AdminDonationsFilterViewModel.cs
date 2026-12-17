namespace DonationHub.Api.ViewModels.Donation.Requests;

public sealed record AdminDonationsFilterViewModel(
    int? Page,
    int? PageSize,
    string? Status,
    Guid? CampaignId,
    Guid? DonorId,
    DateTimeOffset? From,
    DateTimeOffset? To,
    string? SortBy,
    bool Descending);
