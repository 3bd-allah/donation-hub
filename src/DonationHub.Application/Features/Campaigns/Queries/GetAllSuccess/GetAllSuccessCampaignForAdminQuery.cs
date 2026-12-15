using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Campaigns.Common;
using DonationHub.Application.Shared.Paged;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Campaigns.Queries.GetAllSuccess;

public sealed record GetAllSuccessCampaignForAdminQuery(
    int? Page, // pagination
    int? PageSize,
    string? Search, // filter
    Guid? CategoryId,
    string? Status,
    string? SortBy, // sorting
    bool Descending) : IQuery<RequestResponse<PagedResult<CampaignForStaffDto>>>;


public sealed class GetAllSuccessCampaignForAdminQueryHandler(
    IBaseRepository<Campaign> repository,
    TimeProvider timeProvider) :
    IQueryHandler<GetAllSuccessCampaignForAdminQuery, RequestResponse<PagedResult<CampaignForStaffDto>>>
{
    public async Task<RequestResponse<PagedResult<CampaignForStaffDto>>> Handle(
        GetAllSuccessCampaignForAdminQuery request, 
        CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow();

        var query = repository.GetAll()
            .Where(c => c.Status == CampaignStatus.Completed)
            .ApplyPagingQueryFilter(
                null,
                request.Search,
                request.CategoryId,
                request.Status,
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

        var result = await repository.GetPagedResultAsync(
            query,
            request.Page,
            request.PageSize,
            cancellationToken);

        return result;
    }
}