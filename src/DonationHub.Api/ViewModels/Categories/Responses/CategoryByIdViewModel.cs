namespace DonationHub.Api.ViewModels.Categories.Responses;

public sealed record CategoryByIdViewModel(
    string Name,
    string? Description,
    List<CampaignInCategoryItemViewModel> Campaigns);

public sealed record CampaignInCategoryItemViewModel(
    string Title,
    string Description,
    string Status);
