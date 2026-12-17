using DonationHub.Application.Abstractions.Authentication;
using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Donations.Common;
using DonationHub.Application.Shared.Helpers;
using DonationHub.Application.Shared.Paged;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Constants;
using DonationHub.Domain.Entities;

namespace DonationHub.Application.Features.Donations.Queries.GetMine;

public sealed record GetMyDonationsQuery(
    string Language,
    int? Page,
    int? PageSize,
    string? Status,
    string? SortBy,
    bool Descending)
    : IQuery<RequestResponse<PagedResult<DonationListItemDto>>>;

public sealed class GetMyDonationsQueryHandler(
    IBaseRepository<Donation> repository,
    ICurrentUser currentUser)
    : IQueryHandler<GetMyDonationsQuery, RequestResponse<PagedResult<DonationListItemDto>>>
{
    public async Task<RequestResponse<PagedResult<DonationListItemDto>>> Handle(
        GetMyDonationsQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        bool isEnglish = Helpers.GetPreferredLanguage(request.Language) == WebApplicationConstants.DefaultPreferredLanguage;

        var query = repository.GetAll()
            .Where(d => d.DonorUserId == userId)
            .ApplyFilters(request.Status, null, null, null, null)
            .ApplySorting(request.SortBy, request.Descending)
            .Select(d => new DonationListItemDto
            {
                Id = d.Id,
                CampaignId = d.CampaignId,
                CampaignTitle = isEnglish ? d.Campaign.TitleEn : d.Campaign.TitleAr,
                Amount = d.Amount.Amount,
                Currency = d.Amount.Currency.ToString(),
                Status = d.Status,
                CreatedAt = d.CreatedAt,
                CompletedAt = d.CompletedAt,
                ReceiptNumber = d.ReceiptNumber
            });

        return await repository.GetPagedResultAsync(query, request.Page, request.PageSize, cancellationToken);
    }
}
