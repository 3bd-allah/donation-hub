using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Campaigns.Common;
using DonationHub.Application.Shared.Caching;
using DonationHub.Application.Shared.Helpers;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Constants;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Campaigns.Queries.GetById;

public sealed record GetCampaignByIdQuery(Guid Id, string Language) 
    : IQuery<RequestResponse<CampaignDto>>;


public sealed class GetCampaignByIdQueryHandler (
    IBaseRepository<Campaign> repository,
    TimeProvider timeProvider,
    ICacheService cache) 
    : IQueryHandler<GetCampaignByIdQuery, RequestResponse<CampaignDto>>
{
    public async Task<RequestResponse<CampaignDto>> Handle(GetCampaignByIdQuery request, CancellationToken cancellationToken)
    {

        string preferredLanguage = Helpers.GetPreferredLanguage(request.Language);

        bool isEnglish = preferredLanguage == WebApplicationConstants.DefaultPreferredLanguage;

        var utcNow = timeProvider.GetUtcNow();

        var result = await cache.GetOrCreateAsync(
            CacheKeys.CampaignDetails(request),
            async ct => await repository.FirstOrDefaultAsync(
            c => c.Id == request.Id && c.Status == CampaignStatus.Active && c.EndDate > utcNow,
            c => new CampaignDto
            {
                Id = c.Id,
                Title = isEnglish ? c.TitleEn : c.TitleAr,
                Description= isEnglish ? c.DescriptionEn : c.DescriptionAr,
                BannerFileName = c.BannerFileName,
                CategoryName = isEnglish ? c.Category.NameEn : c.Category.NameAr,
                CreatedAt = c.CreatedAt,
                EndDate = c.EndDate,
                GoalAmount = c.GoalAmount, 
                RaisedAmount = c.RaisedAmount,
                CreatedByUserId = c.CreatedByUserId,
                Status = c.Status,
                ProgressPercent = c.ProgressPercent,
                DaysLeft = c.GetDaysLeft(utcNow)
            }, ct,
            noTracking: true
            ),
            cancellationToken: cancellationToken);

        if (result is null || result.EndDate <= utcNow)
            return CampaignErrors.NotFound;

        return result with { DaysLeft = Campaign.CalculateDaysLeft(result.EndDate, utcNow) };
    }
}

