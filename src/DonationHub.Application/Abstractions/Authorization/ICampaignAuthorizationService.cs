using DonationHub.Domain.Entities;

namespace DonationHub.Application.Abstractions.Authorization;

public interface ICampaignAuthorizationService
{
    Task<bool> CanManageAsync(Campaign campaign);
}
