using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Donations.Common;
using DonationHub.Application.Shared.Paged;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;

namespace DonationHub.Application.Features.Donations.Queries.GetAllForAdmin;

public sealed record GetAllDonationsForAdminQuery(
    int? Page,
    int? PageSize,
    string? Status,
    Guid? CampaignId,
    Guid? DonorId,
    DateTimeOffset? From,
    DateTimeOffset? To,
    string? SortBy,
    bool Descending)
    : IQuery<RequestResponse<PagedResult<DonationAdminListItemDto>>>;

public sealed class GetAllDonationsForAdminQueryHandler(IBaseRepository<Donation> repository)
    : IQueryHandler<GetAllDonationsForAdminQuery, RequestResponse<PagedResult<DonationAdminListItemDto>>>
{
    public async Task<RequestResponse<PagedResult<DonationAdminListItemDto>>> Handle(
        GetAllDonationsForAdminQuery request,
        CancellationToken cancellationToken)
    {
        var query = repository.GetAll()
            .ApplyFilters(request.Status, request.CampaignId, request.DonorId, request.From, request.To)
            .ApplySorting(request.SortBy, request.Descending)
            .Select(d => new DonationAdminListItemDto
            {
                Id = d.Id,
                CampaignId = d.CampaignId,
                CampaignTitleAr = d.Campaign.TitleAr,
                CampaignTitleEn = d.Campaign.TitleEn,
                DonorUserId = d.DonorUserId,
                Amount = d.Amount.Amount,
                Currency = d.Amount.Currency.ToString(),
                Status = d.Status,
                CreatedAt = d.CreatedAt,
                CompletedAt = d.CompletedAt,
                ReceiptNumber = d.ReceiptNumber,
                FailureReason = d.FailureReason
            });

        return await repository.GetPagedResultAsync(query, request.Page, request.PageSize, cancellationToken);
    }
}
