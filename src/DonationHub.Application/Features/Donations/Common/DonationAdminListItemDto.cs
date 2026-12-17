using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Donations.Common;

public sealed record DonationAdminListItemDto
{
    public Guid Id { get; init; }
    public Guid CampaignId { get; init; }
    public string CampaignTitleAr { get; init; } = string.Empty;
    public string CampaignTitleEn { get; init; } = string.Empty;
    public Guid DonorUserId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = string.Empty;
    public DonationStatus Status { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; init; }
    public string? ReceiptNumber { get; init; }
    public string? FailureReason { get; init; }
}
