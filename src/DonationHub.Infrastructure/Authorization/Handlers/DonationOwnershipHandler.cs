using DonationHub.Application.Abstractions.Authentication;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using DonationHub.Infrastructure.Authorization.Requirements;
using Microsoft.AspNetCore.Authorization;

namespace DonationHub.Infrastructure.Authorization.Handlers;

public sealed class DonationOwnershipHandler(ICurrentUser currentUser)
    : AuthorizationHandler<DonationOwnershipRequirement, Donation>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        DonationOwnershipRequirement requirement,
        Donation resource)
    {
        var user = currentUser.CurrentUser;

        if (user.IsInRole(nameof(Roles.Admin)))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        if (resource.DonorUserId == currentUser.UserId)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
