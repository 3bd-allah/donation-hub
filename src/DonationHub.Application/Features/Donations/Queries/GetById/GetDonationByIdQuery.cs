using DonationHub.Application.Abstractions.Authorization;
using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Donations.Common;
using DonationHub.Application.Shared.Helpers;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Constants;
using DonationHub.Domain.Entities;

namespace DonationHub.Application.Features.Donations.Queries.GetById;

public sealed record GetDonationByIdQuery(Guid Id, string Language) : IQuery<RequestResponse<DonationDto>>;

public sealed class GetDonationByIdQueryHandler(
    IBaseRepository<Donation> donationRepository,
    IBaseRepository<Campaign> campaignRepository,
    IDonationAuthorizationService donationAuthorizationService)
: IQueryHandler<GetDonationByIdQuery, RequestResponse<DonationDto>>
{
    public async Task<RequestResponse<DonationDto>> Handle(GetDonationByIdQuery request, CancellationToken cancellationToken)
    {
        var donation = await donationRepository.GetByIdAsync(request.Id, cancellationToken);
        if (donation is null)
            return DonationErrors.NotFound;

        var allowed = await donationAuthorizationService.CanAccessAsync(donation);
        if (!allowed)
            return DonationErrors.NotFound;

        bool isEnglish = Helpers.GetPreferredLanguage(request.Language) == WebApplicationConstants.DefaultPreferredLanguage;

        var campaignTitle = await campaignRepository.FirstOrDefaultAsync(
            c => c.Id == donation.CampaignId,
            c => isEnglish ? c.TitleEn : c.TitleAr,
            cancellationToken,
            ignoreQueryFilter: true,
            noTracking: true);

        return new DonationDto
        {
            Id = donation.Id,
            CampaignId = donation.CampaignId,
            DonorUserId = donation.DonorUserId,
            Amount = donation.Amount.Amount,
            Currency = donation.Amount.Currency.ToString(),
            Status = donation.Status,
            CreatedAt = donation.CreatedAt,
            CompletedAt = donation.CompletedAt,
            ReceiptNumber = donation.ReceiptNumber,
            FailureReason = donation.FailureReason,
            CampaignTitle = campaignTitle ?? string.Empty
        };
    }
}
