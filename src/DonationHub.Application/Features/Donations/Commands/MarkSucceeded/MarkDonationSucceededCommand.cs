using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Campaigns.Common;
using DonationHub.Application.Features.Donations.Common;
using DonationHub.Application.Shared.Caching;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace DonationHub.Application.Features.Donations.Commands.MarkSucceeded;

public sealed record MarkDonationSucceededCommand(Guid DonationId) : ITransaction<RequestResponse>;

public sealed class MarkDonationSucceededCommandHandler(
    IBaseRepository<Donation> donationRepository,
    ICampaignRepository campaignRepository,
    IReceiptNumberGenerator receiptNumberGenerator,
    TimeProvider timeProvider,
    ILogger<MarkDonationSucceededCommandHandler> logger,
    ICacheEvictions cacheEvictions)
    : ITransactionHandler<MarkDonationSucceededCommand, RequestResponse>
{
    public async Task<RequestResponse> Handle(MarkDonationSucceededCommand request, CancellationToken cancellationToken)
    {
        var donation = await donationRepository.GetByIdAsync(request.DonationId, cancellationToken);
        if (donation is null)
            return DonationErrors.NotFound;

        if (!donation.CanChangeStatus())
            return DonationErrors.InvalidState;

        var utcNow = timeProvider.GetUtcNow();

        var receiptNumber = await receiptNumberGenerator.NextAsync(utcNow, cancellationToken);
        donation.MarkSucceeded(receiptNumber, utcNow);

        var affectedRows = await campaignRepository.IncreaseRaisedAmountAsync(
            donation.CampaignId,
            donation.Amount.Amount,
            cancellationToken);

        if (affectedRows == 0)
            return CampaignErrors.NotFound;

        var campaign = await campaignRepository.GetByIdAsync(donation.CampaignId, cancellationToken);
        if (campaign is null)
            return CampaignErrors.NotFound;

        if (!campaign.CanAcceptDonation(utcNow))
        {
            logger.LogWarning(
                "Late payment: donation {DonationId} succeeded after campaign {CampaignId} was {CampaignStatus} or ended at {EndDate}",
                donation.Id,
                campaign.Id,
                campaign.Status,
                campaign.EndDate);
        }

        if (campaign.CompleteIfGoalReached())
        {
            logger.LogInformation(
                "Campaign {CampaignId} reached its goal and is now Completed",
                campaign.Id);
        }

        logger.LogInformation(
            "Donation {DonationId} succeeded with receipt {ReceiptNumber}",
            donation.Id,
            receiptNumber);

        cacheEvictions.Group(CacheGroups.CampaignLists);
        foreach (var key in CacheKeys.CampaignDetailsForAllLanguages(campaign.Id))
            cacheEvictions.Key(key);

        return RequestResponse.Ok();
    }
}
