using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Categories.Queries.GetById;

public sealed record CategoryItemForAdminDto(Guid Id,
    string NameAr,
    string NameEn,
    string DescriptionAr,
    string DescriptionEn,
    DateTimeOffset CreatedAt,
    IReadOnlyList<CampaignInCategoryItemForAdminDto> Campaigns);
public sealed record CampaignInCategoryItemForAdminDto(
    Guid Id,
    string TitleAr,
    string TitleEn,
    string DescriptionAr,
    string DescriptionEn,
    CampaignStatus Status);
