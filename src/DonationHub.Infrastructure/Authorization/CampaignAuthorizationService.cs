using DonationHub.Application.Abstractions.Authentication;
using DonationHub.Application.Abstractions.Authorization;
using DonationHub.Domain.Entities;
using DonationHub.Infrastructure.Authorization.Policies;
using Microsoft.AspNetCore.Authorization;

namespace DonationHub.Infrastructure.Authorization
{
    public class CampaignAuthorizationService(
        IAuthorizationService authorizationService,
        ICurrentUser currentUserService) : ICampaignAuthorizationService
    {
        public async Task<bool> CanManageAsync(Campaign campaign)
        {
            var user = currentUserService.CurrentUser;

            if (user is null)
                return false;
            
            var result = await authorizationService.AuthorizeAsync(user, campaign, PolicyNames.CampaignOwner);
            return result.Succeeded;
        }
    }
}
