using DonationHub.Domain.Constants;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Campaigns.Common;

public static class CampaignQueryableExtension
{
    public static IQueryable<Campaign> ApplyPagingQueryFilter(
        this IQueryable<Campaign> query,
        string? language,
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
            bool isValidStatus = Enum.TryParse(status, out CampaignStatus campaignStatus);
            if (isValidStatus)
            {
                query = query.Where(c => c.Status == campaignStatus);
            }
        }

        if (!string.IsNullOrEmpty(search))
        {
            if (!string.IsNullOrEmpty(language))
            {
                bool isEnglish = language == WebApplicationConstants.DefaultPreferredLanguage;
                query = isEnglish ?
                    query.Where(c => c.TitleEn.Contains(search)) :
                    query.Where(c => c.TitleAr.Contains(search));
            }
            else
            {
                query = query.Where(c => c.TitleAr.Contains(search) || c.TitleEn.Contains(search));
            }
        }

        

        var sorted = (sortBy?.ToLower(), descending) switch
        {
            ("end_date", false) => query.OrderBy(c => c.EndDate),
            ("end_date", true) => query.OrderByDescending(c => c.EndDate),
            ("raised_amount", false) => query.OrderBy(c => c.RaisedAmount),
            ("raised_amount", true) => query.OrderByDescending(c => c.RaisedAmount),
            _ => query.OrderByDescending(c => c.CreatedAt) // default
        };
        var sortedTieBreakerQuery = sorted.ThenBy(c => c.Id);

        return sortedTieBreakerQuery;

    }
}
