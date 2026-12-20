using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Campaigns.Common;

public static class CampaignQueryableExtension
{
    public static IQueryable<Campaign> ApplyPagingQueryFilter(
        this IQueryable<Campaign> query,
        string? search, // filter
        Guid? categoryId,
        string? status,
        string? sortBy, // sorting
        bool descending)
    {
        if(categoryId.HasValue)
        {
            query = query.Where(c => c.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrEmpty(status))
        {
            bool isValidStatus = Enum.TryParse(status, ignoreCase: true, out CampaignStatus campaignStatus)
                && Enum.IsDefined(campaignStatus);
            if (isValidStatus)
            {
                query = query.Where(c => c.Status == campaignStatus);
            }
        }

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(c => c.TitleAr.Contains(search) || c.TitleEn.Contains(search));
        }

        

        var sorted = (sortBy?.ToLower(), descending) switch
        {
            ("end_date", false) => query.OrderBy(c => c.EndDate),
            ("end_date", true) => query.OrderByDescending(c => c.EndDate),
            ("raised_amount", false) => query.OrderBy(c => c.RaisedAmount.Amount),
            ("raised_amount", true) => query.OrderByDescending(c => c.RaisedAmount.Amount),
            _ => query.OrderByDescending(c => c.CreatedAt) // default
        };
        var sortedTieBreakerQuery = sorted.ThenBy(c => c.Id);

        return sortedTieBreakerQuery;

    }
}
