namespace DonationHub.Api.ViewModels.Donation.Responses;

public sealed record DonationListForAdminResponseViewModel(
    Guid Id,
    Guid CampaignId,
    string CampaignTitleAr,
    string CampaignTitleEn,
    Guid DonorUserId,
    decimal Amount,
    string Currency,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    string? ReceiptNumber,
    string? FailureReason);
