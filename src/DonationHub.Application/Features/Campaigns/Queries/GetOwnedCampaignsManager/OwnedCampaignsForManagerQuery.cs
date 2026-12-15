using DonationHub.Application.Abstractions.Authentication;
using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Campaigns.Common;
using DonationHub.Application.Shared.Paged;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Campaigns.Queries.GetOwnedCampaignsManager;

public sealed record OwnedCampaignsForManagerQuery(
    string Language,
    int? Page, // pagination
    int? PageSize, 
    string? Search, // filter
    Guid? CategoryId,
    string? Status, 
    string? SortBy, // sorting
    bool Descending) 
: IQuery<RequestResponse<PagedResult<OwnedCampaignInfoDto>>>;

public sealed class OwnedCampaignsForManagerQueryHandler(
    IBaseRepository<Campaign> repository,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
: IQueryHandler<OwnedCampaignsForManagerQuery, RequestResponse<PagedResult<OwnedCampaignInfoDto>>>
{
    public async Task<RequestResponse<PagedResult<OwnedCampaignInfoDto>>> Handle(
        OwnedCampaignsForManagerQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var query = repository.GetAll()
            .Where(c => c.CreatedByUserId == userId)
            .ApplyPagingQueryFilter(
                request.Language,
                request.Search,
                request.CategoryId,
                request.Status,
                request.SortBy,
                request.Descending);

        var campaignsResponsesQuery = query
            .Select(c => new OwnedCampaignInfoDto
            {
                Id= c.Id,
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
                Currency = c.RaisedAmount.Currency.ToString(),
                RowVersion = c.RowVersion,
                Status = c.Status,
                ProgressPercent = c.ProgressPercent,
                DaysLeft = c.GetDaysLeft(timeProvider.GetUtcNow())
                
            });

        var campaigns = await repository.GetPagedResultAsync(
            campaignsResponsesQuery,
            request.Page,
            request.PageSize,
            cancellationToken);

        return campaigns;
    }
}