using DonationHub.Application.Abstractions.Authentication;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using DonationHub.Infrastructure.Authorization.Requirements;
using Microsoft.AspNetCore.Authorization;

namespace DonationHub.Infrastructure.Authorization.Handlers;

public sealed class CampaignOwnershipHandler (ICurrentUser currentUser) 
    : AuthorizationHandler<CampaignOwnershipRequirement, Campaign>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, 
        CampaignOwnershipRequirement requirement, 
        Campaign resource)
    {
        var user = currentUser.CurrentUser; 
        
        if (user.IsInRole(nameof(Roles.Admin)))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        if (!user.IsInRole(nameof(Roles.CampaignManager)))
            return Task.CompletedTask;

        var userId = currentUser.UserId;

        if (resource.CreatedByUserId == userId)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
