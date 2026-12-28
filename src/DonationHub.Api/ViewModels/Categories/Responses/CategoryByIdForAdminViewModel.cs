namespace DonationHub.Api.ViewModels.Categories.Responses;

public sealed record CategoryByIdForAdminViewModel(
    string NameAr,
    string NameEn,
    string DescriptionAr,
    string DescriptionEn,
    List<CampaignInCategoryItemForAdminViewModel> Campaigns);

public sealed record CampaignInCategoryItemForAdminViewModel(
    string TitleAr,
    string TitleEn,
    string DescriptionAr,
    string DescriptionEn,
    string Status);
