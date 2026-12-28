using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Categories.Queries.GetById;

public sealed record CategoryItemDto(
    Guid Id,
    string Name,
    string? Description,
    DateTimeOffset CreatedAt,
    IReadOnlyList<CampaignInCategoryItemDto> Campaigns);

public sealed record CampaignInCategoryItemDto(
    Guid Id,
    string Title,
    string Description,
    CampaignStatus Status);
