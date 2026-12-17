using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Donations.Common;

public sealed record DonationDto
{
    public Guid Id { get; init; }
    public Guid CampaignId { get; init; }
    public Guid DonorUserId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = string.Empty;
    public DonationStatus Status { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; init; }
    public string? ReceiptNumber { get; init; }
    public string? FailureReason { get; init; }
    public string CampaignTitle { get; init; } = string.Empty;
}
