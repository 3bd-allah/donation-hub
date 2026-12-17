using DonationHub.Domain.Entities;

namespace DonationHub.Application.Abstractions.Persistence;

public interface ICampaignRepository : IBaseRepository<Campaign>
{
    Task<int> IncreaseRaisedAmountAsync(Guid campaignId, decimal amount, CancellationToken cancellationToken = default);
}
