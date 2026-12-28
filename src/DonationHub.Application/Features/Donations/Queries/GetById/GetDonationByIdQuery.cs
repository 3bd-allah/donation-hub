using DonationHub.Application.Abstractions.Authorization;
using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Donations.Common;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Donations.Queries.GetById;

public sealed record GetDonationByIdQuery(Guid Id, PreferredLanguage Language) : IQuery<RequestResponse<DonationDto>>;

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

        bool isEnglish = request.Language == PreferredLanguage.en;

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
