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
    TimeProvider timeProvider)
    : IQueryHandler<GetCampaignByIdStaffQuery, RequestResponse<CampaignForStaffDto>>
{
    public async Task<RequestResponse<CampaignForStaffDto>> Handle(GetCampaignByIdStaffQuery request, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow();
        var result = await repository.FirstOrDefaultAsync(
            c => c.Id == request.Id && c.Status == CampaignStatus.Active,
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
                Status = c.Status
            }, cancellationToken,
            noTracking: true
            );

        if (result is null)
            return CampaignErrors.NotFound;

        return result;
    }
}
