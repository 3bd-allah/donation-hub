using Microsoft.AspNetCore.Authorization;

namespace DonationHub.Infrastructure.Authorization.Requirements;

public sealed class CampaignOwnershipRequirement : IAuthorizationRequirement;
