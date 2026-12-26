using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Campaigns.Common;
using DonationHub.Application.Shared.Caching;
using DonationHub.Application.Shared.Paged;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Campaigns.Queries.GetAllActive;

public sealed record GetAllActiveCampaignsForAdminQuery(
    int? Page, // pagination
    int? PageSize,
    string? Search, // filter
    Guid? CategoryId,
    string? SortBy, // sorting
    bool Descending) : IQuery<RequestResponse<PagedResult<CampaignForStaffDto>>>;

public sealed class GetAllActiveCampaignsForAdminQueryHandler(
    IBaseRepository<Campaign> repository,
    TimeProvider timeProvider,
    ICacheService cache)
    : IQueryHandler<GetAllActiveCampaignsForAdminQuery, RequestResponse<PagedResult<CampaignForStaffDto>>>
{
    public async Task<RequestResponse<PagedResult<CampaignForStaffDto>>> Handle(
        GetAllActiveCampaignsForAdminQuery request, 
        CancellationToken cancellationToken)
    {

        var utcNow = timeProvider.GetUtcNow();

        var query = repository.GetAll()
            .Where(c => c.Status == CampaignStatus.Active && c.EndDate > utcNow)
            .ApplyPagingQueryFilter(
                request.Search,
                request.CategoryId,
                null,
                request.SortBy,
                request.Descending
            ).Select(c => new CampaignForStaffDto
            {
                Id = c.Id,
                TitleAr = c.TitleAr,
                TitleEn = c.TitleEn,
                DescriptionAr = c.DescriptionAr,
                DescriptionEn = c.DescriptionEn,
                BannerFileName = c.BannerFileName,
                CategoryNameAr = c.Category.NameAr,
                CategoryNameEn = c.Category.NameEn,
                CreatedAt = c.CreatedAt,
                EndDate = c.EndDate,
                GoalAmount = c.GoalAmount,
                RaisedAmount = c.RaisedAmount,
                RowVersion = c.RowVersion,
                CreatedByUserId = c.CreatedByUserId,
                Status = c.Status
            });

        var result = await cache.GetOrCreateAsync(
            CacheKeys.ActiveCampaignsListForAdmin(request),
            async ct => await repository.GetPagedResultAsync(
                query,
                request.Page,
                request.PageSize,
                ct),
            group: CacheGroups.CampaignLists,
            cancellationToken: cancellationToken);

        return result!;

    }
}