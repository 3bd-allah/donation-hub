using DonationHub.Api.Shared;
using DonationHub.Api.ViewModels.Admin.Requests;
using DonationHub.Api.ViewModels.Donation.Requests;
using DonationHub.Api.ViewModels.Donation.Responses;
using DonationHub.Application.Features.Authentication.CreateUser;
using DonationHub.Application.Features.Donations.Commands.MarkSucceeded;
using DonationHub.Application.Features.Donations.Queries.GetAllForAdmin;
using DonationHub.Application.Resources;
using DonationHub.Application.Shared.Paged;
using DonationHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DonationHub.Api.Controllers
{
    [Authorize(Roles = nameof(Roles.Admin))]
    public class AdminController (ISender sender ) : BaseController
    {
        [HttpPost("staff")]
        public async Task<ActionResult<EndpointResponse>> AdminStaff(CreateUserRequestViewModel request, CancellationToken ct)
        {
            var result = await sender.Send(new CreateUserOrchestrator(
                request.Email,
                request.FullName,
                request.Password,
                request.ConfirmPassword,
                request.Role,
                request.PreferredLanguage!), ct);

            var response = ResultMapper.Map(result,
                successMessageKey: MessageKeys.Success.UserCreated,
                successStatusCode: 201);

            return StatusCode(response.StatusCode, response);
        }

        [HttpGet("donations")]
        public async Task<ActionResult> Donations([FromQuery] AdminDonationsFilterViewModel request, CancellationToken ct)
        {
            var result = await sender.Send(new GetAllDonationsForAdminQuery(
                request.Page,
                request.PageSize,
                request.Status,
                request.CampaignId,
                request.DonorId,
                request.From,
                request.To,
                request.SortBy,
                request.Descending), ct);

            var response = ResultMapper.Map(result,
                res => new PagedResult<DonationListForAdminResponseViewModel>
                {
                    Items = res.Items.Select(dto => new DonationListForAdminResponseViewModel(
                        dto.Id,
                        dto.CampaignId,
                        dto.CampaignTitleAr,
                        dto.CampaignTitleEn,
                        dto.DonorUserId,
                        dto.Amount,
                        dto.Currency,
                        dto.Status.ToString(),
                        dto.CreatedAt,
                        dto.CompletedAt,
                        dto.ReceiptNumber,
                        dto.FailureReason)).ToList(),
                    PageNumber = res.PageNumber,
                    PageSize = res.PageSize,
                    TotalCount = res.TotalCount
                },
                successStatusCode: StatusCodes.Status200OK);

            return StatusCode(response.StatusCode, response);
        }

        // TODO: WebHook instead of simulate the success of the donation
        [HttpPost("donations/{id:guid}/mark-succeeded")]
        public async Task<ActionResult<EndpointResponse>> MarkDonationSucceeded(Guid id, CancellationToken ct)
        {
            var result = await sender.Send(new MarkDonationSucceededCommand(id), ct);

            var response = ResultMapper.Map(result,
                successMessageKey: MessageKeys.Success.DonationSucceeded,
                successStatusCode: StatusCodes.Status200OK);

            return StatusCode(response.StatusCode, response);
        }
    }
}