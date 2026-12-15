using DonationHub.Domain.Enums;
using DonationHub.Domain.ValueObjects;

namespace DonationHub.Application.Features.Campaigns.Queries.GetOwnedCampaignsManager;

public sealed record OwnedCampaignInfoDto
{
    public Guid Id { get; set; }
    public string TitleAr { get; init; } = string.Empty;
    public string TitleEn { get; init; } = string.Empty;
    public string DescriptionAr { get; init; } = string.Empty;
    public string DescriptionEn { get; init; } = string.Empty;
    public Money GoalAmount { get; init; } = default!;
    public Money RaisedAmount { get; init; } = default!;
    public string Currency { get; set; } = string.Empty;
    public DateTimeOffset EndDate { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public string? BannerFileName { get; init; }
    public CampaignStatus Status { get; init; }
    public byte[] RowVersion { get; init; } = default!;
    public string CategoryNameAr { get; init; } = string.Empty;
    public string CategoryNameEn { get; init; } = string.Empty;
    public double ProgressPercent { get; init; }
    public uint DaysLeft { get; init; }
}
