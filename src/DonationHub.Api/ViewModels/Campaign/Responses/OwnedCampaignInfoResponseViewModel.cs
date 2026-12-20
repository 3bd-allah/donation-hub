namespace DonationHub.Api.ViewModels.Campaign.Responses;

public sealed record OwnedCampaignInfoResponseViewModel(
    Guid Id,
    string TitleAr,
    string TitleEn,
    string DescriptionAr,
    string DescriptionEn,
    decimal GoalAmount,
    decimal RaisedAmount,
    string Currency,
    DateTimeOffset EndDate,
    DateTimeOffset CreatedAt,
    string? BannerFileName,
    string Status,
    byte[] RowVersion,
    string CategoryNameAr,
    string CategoryNameEn,
    double ProgressPercent,
    uint DaysLeft);
