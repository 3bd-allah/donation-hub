using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Donations.Common;

public static class DonationQueryableExtension
{
    public static IQueryable<Donation> ApplyFilters(
        this IQueryable<Donation> query,
        string? status,
        Guid? campaignId,
        Guid? donorId,
        DateTimeOffset? from,
        DateTimeOffset? to)
    {
        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse(status, ignoreCase: true, out DonationStatus donationStatus) &&
            Enum.IsDefined(donationStatus))
        {
            query = query.Where(d => d.Status == donationStatus);
        }

        if (campaignId.HasValue)
            query = query.Where(d => d.CampaignId == campaignId.Value);

        if (donorId.HasValue)
            query = query.Where(d => d.DonorUserId == donorId.Value);

        if (from.HasValue)
            query = query.Where(d => d.CreatedAt >= from.Value);

        if (to.HasValue)
            query = query.Where(d => d.CreatedAt <= to.Value);

        return query;
    }

    public static IQueryable<Donation> ApplySorting(
        this IQueryable<Donation> query,
        string? sortBy,
        bool descending)
    {
        var sorted = (sortBy?.ToLowerInvariant(), descending) switch
        {
            ("amount", false) => query.OrderBy(d => d.Amount.Amount),
            ("amount", true) => query.OrderByDescending(d => d.Amount.Amount),
            ("created_at", false) => query.OrderBy(d => d.CreatedAt),
            _ => query.OrderByDescending(d => d.CreatedAt)
        };

        return sorted.ThenBy(d => d.Id);
    }
}
