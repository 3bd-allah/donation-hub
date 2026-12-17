using DonationHub.Application.Abstractions.Authentication;
using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Campaigns.Common;
using DonationHub.Application.Features.Donations.Common;
using DonationHub.Application.Options;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;
using DonationHub.Domain.ValueObjects;
using Microsoft.Extensions.Options;

namespace DonationHub.Application.Features.Donations.Commands.Create;

public sealed record CreateDonationCommand(Guid CampaignId, decimal Amount) 
    : ICommand<RequestResponse<Guid>>;

public sealed class CreateDonationCommandHandler(
    IBaseRepository<Campaign> campaignRepository,
    IBaseRepository<Donation> donationRepository,
    ICurrentUser currentUser,
    IOptions<DonationOptions> donationOptions,
    TimeProvider timeProvider)
    : ICommandHandler<CreateDonationCommand, RequestResponse<Guid>>
{
    public async Task<RequestResponse<Guid>> Handle(CreateDonationCommand request, CancellationToken cancellationToken)
    {
        var campaign = await campaignRepository.GetByIdAsync(request.CampaignId, cancellationToken);
        if (campaign is null)
            return CampaignErrors.NotFound;

        var utcNow = timeProvider.GetUtcNow();

        if (!campaign.CanAcceptDonation(utcNow))
            return CampaignErrors.NotActive;

        var options = donationOptions.Value;
        if (!Donation.IsAmountInRange(request.Amount, options.MinAmount, options.MaxAmount))
            return DonationErrors.AmountOutOfRange;

        var amount = new Money(request.Amount, campaign.GoalAmount.Currency.ToString());

        var donation = Donation.Create(
            campaign,
            currentUser.UserId,
            amount,
            options.MinAmount,
            options.MaxAmount,
            utcNow);

        donationRepository.Add(donation);

        return donation.Id;
    }
}
