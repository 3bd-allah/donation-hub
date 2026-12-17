using DonationHub.Application.Abstractions.Authentication;
using DonationHub.Application.Abstractions.Authorization;
using DonationHub.Domain.Entities;
using DonationHub.Infrastructure.Authorization.Policies;
using Microsoft.AspNetCore.Authorization;

namespace DonationHub.Infrastructure.Authorization;

public class DonationAuthorizationService(
    IAuthorizationService authorizationService,
    ICurrentUser currentUserService) : IDonationAuthorizationService
{
    public async Task<bool> CanAccessAsync(Donation donation)
    {
        var user = currentUserService.CurrentUser;

        if (user is null)
            return false;

        var result = await authorizationService.AuthorizeAsync(user, donation, PolicyNames.DonationOwner);
        return result.Succeeded;
    }
}
