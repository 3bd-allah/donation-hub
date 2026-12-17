using DonationHub.Domain.Entities;

namespace DonationHub.Application.Abstractions.Authorization;

public interface IDonationAuthorizationService
{
    Task<bool> CanAccessAsync(Donation donation);
}
