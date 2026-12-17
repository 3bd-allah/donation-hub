namespace DonationHub.Api.ViewModels.Donation.Responses;

public sealed record DonationByIdResponseViewModel(
    Guid Id,
    Guid CampaignId,
    string CampaignTitle,
    decimal Amount,
    string Currency,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    string? ReceiptNumber,
    string? FailureReason);
