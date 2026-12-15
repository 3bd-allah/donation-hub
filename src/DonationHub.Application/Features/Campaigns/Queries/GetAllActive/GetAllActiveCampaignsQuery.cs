using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Campaigns.Common;
using DonationHub.Application.Shared.Helpers;
using DonationHub.Application.Shared.Paged;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Constants;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Campaigns.Queries.GetAllActive;

public sealed record GetAllActiveCampaignsQuery(
    string Language,
    int? Page, // pagination
    int? PageSize,
    string? Search, // filter
    Guid? CategoryId,
    string? Status ,
    string? SortBy, // sorting
    bool Descending) : IQuery<RequestResponse<PagedResult<CampaignDto>>>;


public sealed class GetAllActiveCampaignsQueryHandler(
    IBaseRepository<Campaign> repository,
    TimeProvider timeProvider )
: IQueryHandler<GetAllActiveCampaignsQuery, RequestResponse<PagedResult<CampaignDto>>>
{
    public async Task<RequestResponse<PagedResult<CampaignDto>>> Handle(GetAllActiveCampaignsQuery request, CancellationToken cancellationToken)
    {
        string preferredLanguage = Helpers.GetPreferredLanguage(request.Language);
        var utcNow = timeProvider.GetUtcNow();

        bool isEnglish = preferredLanguage == WebApplicationConstants.DefaultPreferredLanguage;

        var query = repository.GetAll()
            .Where(c => c.Status == CampaignStatus.Active)
            .ApplyPagingQueryFilter(
                request.Language,
                request.Search,
                request.CategoryId,
                request.Status,
                request.SortBy,
                request.Descending
            ).Select(
                c => new CampaignDto
                    {
                        Id = c.Id,
                        Title = isEnglish ? c.TitleEn : c.TitleAr,
                        Description = isEnglish ? c.DescriptionEn : c.DescriptionAr,
                        BannerFileName = c.BannerFileName,
                        CategoryName = isEnglish ? c.Category.NameEn : c.Category.NameAr,
                        CreatedAt = c.CreatedAt,
                        EndDate = c.EndDate,
                        GoalAmount = c.GoalAmount,
                        RaisedAmount = c.RaisedAmount,
                        CreatedByUserId = c.CreatedByUserId,
                        Status = c.Status
                    }
            );

        var result = await repository.GetPagedResultAsync(
            query, 
            request.Page, 
            request.PageSize, 
            cancellationToken);

        return result;
    }
}
