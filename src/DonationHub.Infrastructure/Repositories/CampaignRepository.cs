using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Domain.Entities;
using DonationHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DonationHub.Infrastructure.Repositories;

public class CampaignRepository : BaseRepository<Campaign>, ICampaignRepository
{
    private readonly AppDbContext _context;
    private readonly TimeProvider _timeProvider;

    public CampaignRepository(AppDbContext context, TimeProvider timeProvider) : base(context)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public Task<int> IncreaseRaisedAmountAsync(Guid campaignId, decimal amount, CancellationToken cancellationToken = default)
    {
        var utcNow = _timeProvider.GetUtcNow();

        return _context.Campaigns
            .Where(c => c.Id == campaignId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(c => c.RaisedAmount.Amount, c => c.RaisedAmount.Amount + amount)
                .SetProperty(c => c.UpdatedAt, utcNow),
                cancellationToken);
    }
}
