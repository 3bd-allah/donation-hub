using DonationHub.Api.RateLimiting;
using DonationHub.Api.Shared;
using DonationHub.Api.ViewModels.Donation.Requests;
using DonationHub.Api.ViewModels.Donation.Responses;
using DonationHub.Application.Features.Donations.Commands.Create;
using DonationHub.Application.Features.Donations.Queries.GetById;
using DonationHub.Application.Features.Donations.Queries.GetMine;
using DonationHub.Application.Shared.Paged;
using DonationHub.Domain.Constants;
using DonationHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DonationHub.Api.Controllers;

public class DonationsController(ISender sender) : BaseController
{
    [Authorize(Roles = $"{nameof(Roles.Donor)},{nameof(Roles.CampaignManager)},{nameof(Roles.Admin)}")]
    [EnableRateLimiting(RateLimitingPolicyNames.Donations)]
    [HttpPost("~/api/v{version:apiVersion}/campaigns/{campaignId:guid}/donations")]
    public async Task<ActionResult> Create(Guid campaignId, CreateDonationRequestViewModel request, CancellationToken ct)
    {
        var result = await sender.Send(new CreateDonationCommand(campaignId, request.Amount), ct);

        var response = ResultMapper.Map(result,
            id => new CreatedDonationResponseViewModel(id),
            successMessage: "Created",
            StatusCodes.Status201Created);

        if (!response.Success || response.Data is null)
            return StatusCode(response.StatusCode, response);

        return CreatedAtAction(nameof(GetById), new { id = response.Data.Id }, response);
    }

    [Authorize]
    [HttpGet("mine")]
    public async Task<ActionResult> Mine([FromQuery] MyDonationsFilterViewModel request, CancellationToken ct)
    {
        string language = ExtractAcceptLanguage();

        var result = await sender.Send(new GetMyDonationsQuery(
            language,
            request.Page,
            request.PageSize,
            request.Status,
            request.SortBy,
            request.Descending), ct);

        var response = ResultMapper.Map(result,
            res => new PagedResult<DonationListResponseViewModel>
            {
                Items = res.Items.Select(dto => new DonationListResponseViewModel(
                    dto.Id,
                    dto.CampaignId,
                    dto.CampaignTitle,
                    dto.Amount,
                    dto.Currency,
                    dto.Status.ToString(),
                    dto.CreatedAt,
                    dto.CompletedAt,
                    dto.ReceiptNumber)).ToList(),
                PageNumber = res.PageNumber,
                PageSize = res.PageSize,
                TotalCount = res.TotalCount
            },
            successStatusCode: StatusCodes.Status200OK);

        return StatusCode(response.StatusCode, response);
    }

    [Authorize]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult> GetById(Guid id, CancellationToken ct)
    {
        string language = ExtractAcceptLanguage();

        var result = await sender.Send(new GetDonationByIdQuery(id, language), ct);

        var response = ResultMapper.Map(result,
            dto => new DonationByIdResponseViewModel(
                dto.Id,
                dto.CampaignId,
                dto.CampaignTitle,
                dto.Amount,
                dto.Currency,
                dto.Status.ToString(),
                dto.CreatedAt,
                dto.CompletedAt,
                dto.ReceiptNumber,
                dto.FailureReason),
            successStatusCode: StatusCodes.Status200OK);

        return StatusCode(response.StatusCode, response);
    }

    private string ExtractAcceptLanguage()
    {
        string? acceptLanguage = Request.Headers.AcceptLanguage.ToString();

        return string.IsNullOrEmpty(acceptLanguage) || acceptLanguage.Length < 2
            ? WebApplicationConstants.DefaultPreferredLanguage
            : acceptLanguage[..2];
    }
}
