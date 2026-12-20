using DonationHub.Application.Abstractions.Authorization;
using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Campaigns.Common;
using DonationHub.Application.Shared.Helpers;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Constants;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Campaigns.Queries.GetById;

public sealed record GetCampaignByIdStaffQuery(Guid Id) : IQuery<RequestResponse<CampaignForStaffDto>>;

public sealed class GetCampaignByIdStaffQueryHandler(
    IBaseRepository<Campaign> repository,
    ICampaignAuthorizationService campaignAuthorizationService,
    TimeProvider timeProvider)
    : IQueryHandler<GetCampaignByIdStaffQuery, RequestResponse<CampaignForStaffDto>>
{
    public async Task<RequestResponse<CampaignForStaffDto>> Handle(GetCampaignByIdStaffQuery request, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow();

        var campaign = await repository.GetByIdAsync(request.Id, cancellationToken);
        if (campaign is null || campaign.Status != CampaignStatus.Active)
            return CampaignErrors.NotFound;

        var allowed = await campaignAuthorizationService.CanManageAsync(campaign);
        if (!allowed)
            return CampaignErrors.NotFound;

        var result = await repository.FirstOrDefaultAsync(
            c => c.Id == request.Id,
            c => new CampaignForStaffDto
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
                Status = c.Status,
                ProgressPercent = c.ProgressPercent,
                DaysLeft = c.GetDaysLeft(utcNow)
            }, cancellationToken,
            noTracking: true
            );

        if (result is null)
            return CampaignErrors.NotFound;

        return result;
    }
}
