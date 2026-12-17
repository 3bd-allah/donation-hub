using DonationHub.Domain.Enums;
using DonationHub.Domain.Exceptions.Donation;
using DonationHub.Domain.Exceptions.Money;
using DonationHub.Domain.Interfaces;
using DonationHub.Domain.Primitives;
using DonationHub.Domain.ValueObjects;

namespace DonationHub.Domain.Entities;

public sealed class Donation : Entity, IAuditable
{
    // Campaign
    public Guid CampaignId { get; private set; }
    public Campaign Campaign { get; private set; } = null!;

    // Application User
    public Guid DonorUserId { get; private set; }

    // Donation Options
    public Money Amount { get; private set; } = null!;
    public DonationStatus Status { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public string? FailureReason { get; private set; }

    public string? ReceiptNumber { get; private set; }
    public string? ReceiptFileName { get; private set; }

    // Audit
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }


    // private pramaterless constructor for EF Core
    private Donation()
    {
    }

    private Donation(
        Guid campaignId,
        Guid donorUserId,
        Money amount,
        DateTimeOffset utcNow)
    {
        CampaignId = campaignId;
        DonorUserId = donorUserId;
        Amount = amount;
        Status = DonationStatus.Pending;
        CreatedAt = utcNow;
    }

    public static bool IsAmountInRange(decimal amount, decimal minAmount, decimal maxAmount)
        => amount >= minAmount && amount <= maxAmount;

    public bool CanChangeStatus()
        => Status == DonationStatus.Pending;

    public static Donation Create(
        Campaign campaign,
        Guid donorUserId,
        Money amount,
        decimal minAmount,
        decimal maxAmount,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        ArgumentNullException.ThrowIfNull(amount);

        campaign.EnsureCanAcceptDonation(utcNow);

        if (!IsAmountInRange(amount.Amount, minAmount, maxAmount))
            throw DonationExceptions.AmountOutOfRange(minAmount, maxAmount);

        if (amount.Currency != campaign.GoalAmount.Currency)
            throw MoneyExceptions.Currency("Donation currency must match the campaign currency.");

        return new Donation(campaign.Id, donorUserId, amount, utcNow);
    }

    public void MarkSucceeded(string receiptNumber, DateTimeOffset utcNow)
    {
        if (!CanChangeStatus())
            throw DonationExceptions.InvalidState;

        if (string.IsNullOrWhiteSpace(receiptNumber))
            throw DonationExceptions.InvalidReceiptNumber;

        Status = DonationStatus.Succeeded;
        CompletedAt = utcNow;
        ReceiptNumber = receiptNumber;
    }

    public void MarkFailed(string reason, DateTimeOffset utcNow)
    {
        if (!CanChangeStatus())
            throw DonationExceptions.InvalidState;

        Status = DonationStatus.Failed;
        FailureReason = reason;
        CompletedAt = utcNow;
    }
}
