using Azure;
using DonationHub.Api.Shared;
using DonationHub.Api.ViewModels.Campaign.Requests;
using DonationHub.Api.ViewModels.Campaign.Responses;
using DonationHub.Application.Features.Campaigns.Commands.Create;
using DonationHub.Application.Features.Campaigns.Commands.Delete;
using DonationHub.Application.Features.Campaigns.Commands.Update;
using DonationHub.Application.Features.Campaigns.Queries.GetAllActive;
using DonationHub.Application.Features.Campaigns.Queries.GetAllSuccess;
using DonationHub.Application.Features.Campaigns.Queries.GetById;
using DonationHub.Application.Features.Campaigns.Queries.GetOwnedCampaignsManager;
using DonationHub.Application.Shared.Paged;
using DonationHub.Domain.Constants;
using DonationHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DonationHub.Api.Controllers;

public class CampaignsController ( ISender sender ) : BaseController
{

    [Authorize(Roles = $"{nameof(Roles.Admin)},{nameof(Roles.CampaignManager)}")]
    [HttpPost]
    public async Task<ActionResult> Create(CreateCampaignRequestViewModel request, CancellationToken ct)
    {
        var result = await sender.Send(new CreateCampaignCommand(
            request.TitleAr,
            request.TitleEn,
            request.DescriptionAr,
            request.DescriptionEn,
            request.GoalAmount,
            request.Currency,
            request.EndDate,
            request.CategoryId,
            request.BannerFileName
            ), ct);

        var response = ResultMapper.Map(result,
            dtoId => new {Id = dtoId},
            successMessage: "Created",
            StatusCodes.Status201Created);

        var id = response.Data?.Id;
        
        return id is null? 
            StatusCode(response.StatusCode, response) :
            CreatedAtAction(
                nameof(GetById),
                new { id },
                null);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult> GetById (Guid id, CancellationToken ct)
    {
        string language = ExtractAcceptLanguage();

        var result = await sender.Send(new GetCampaignByIdQuery(id, language), ct);

        var response = ResultMapper.Map(result,
            dto => new CampaignByIdResponseViewModel(
                dto.Id,
                dto.Title,
                dto.Description,
                dto.GoalAmount.Amount,
                dto.RaisedAmount.Amount,
                dto.GoalAmount.Currency.ToString(),
                dto.EndDate,
                dto.CreatedAt,
                dto.BannerFileName,
                dto.Status.ToString(),
                dto.CreatedByUserId,
                dto.CategoryName,
                dto.ProgressPercent,
                dto.DaysLeft
                ),
            successStatusCode: StatusCodes.Status200OK);

        return StatusCode(response.StatusCode, response);

    }

    [Authorize(Roles = $"{nameof(Roles.Admin)},{nameof(Roles.CampaignManager)}")]
    [HttpGet("staff/{id:guid}")]
    public async Task<ActionResult> GetByIdForStaff(Guid id, CancellationToken ct)
    {

        var result = await sender.Send(new GetCampaignByIdStaffQuery(id), ct);

        var response = ResultMapper.Map(result,
            dto => new CampaignByIdStaffResponseViewModel(
                dto.Id,
                dto.TitleAr,
                dto.TitleEn,    
                dto.DescriptionAr,
                dto.DescriptionEn,
                dto.GoalAmount.Amount,
                dto.RaisedAmount.Amount,
                dto.GoalAmount.Currency.ToString(),
                dto.EndDate,
                dto.CreatedAt,
                dto.BannerFileName,
                dto.Status.ToString(),
                dto.RowVersion,
                dto.CreatedByUserId,
                dto.CategoryNameAr,
                dto.CategoryNameEn,
                dto.ProgressPercent,
                dto.DaysLeft
                ),
            successStatusCode: StatusCodes.Status200OK);

        return StatusCode(response.StatusCode, response);

    }

    [HttpGet]
    public async Task<ActionResult> GetAllActive ([FromQuery] PagedQueryFilterViewModel request, CancellationToken ct)
    {
        string language = ExtractAcceptLanguage();

        var result = await sender.Send(new GetAllActiveCampaignsQuery(
            language,
            request.Page,
            request.PageSize,
            request.Search,
            request.CategoryId,
            request.Status,
            request.SortBy,
            request.Descending), ct);

        var response = ResultMapper.Map(result,
            res => new PagedResult<CampaignListResponseViewModel>
            {
                Items = res.Items.Select(dto =>
                    new CampaignListResponseViewModel(
                        dto.Id,
                        dto.Title,
                        dto.Description,
                        dto.GoalAmount.Amount,
                        dto.RaisedAmount.Amount,
                        dto.GoalAmount.Currency.ToString(),
                        dto.EndDate,
                        dto.CreatedAt,
                        dto.BannerFileName,
                        dto.Status.ToString(),
                        dto.CreatedByUserId,
                        dto.CategoryName)
                ).ToList(),
                PageNumber = res.PageNumber,
                PageSize = res.PageSize,
                TotalCount = res.TotalCount
            },
    successStatusCode: StatusCodes.Status200OK);

        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("success-stories")]
    public async Task<ActionResult> GetAllSuccess ([FromQuery] PagedQueryFilterViewModel request, CancellationToken ct)
    {
        string language = ExtractAcceptLanguage();

        var result = await sender.Send(new GetAllSuccessCampaignsQuery(
            language,
            request.Page,
            request.PageSize,
            request.Search,
            request.CategoryId,
            request.Status,
            request.SortBy,
            request.Descending), ct);

        var response = ResultMapper.Map(result,
            res => new PagedResult<CampaignListResponseViewModel>()
            {
                Items = res.Items.Select(dto =>
                new CampaignListResponseViewModel(
                    dto.Id,
                    dto.Title,
                    dto.Description,
                    dto.GoalAmount.Amount,
                    dto.RaisedAmount.Amount,
                    dto.GoalAmount.Currency.ToString(),
                    dto.EndDate,
                    dto.CreatedAt,
                    dto.BannerFileName,
                    dto.Status.ToString(),
                    dto.CreatedByUserId,
                    dto.CategoryName)
                ).ToList(),
                PageNumber = res.PageNumber,
                PageSize = res.PageSize,
                TotalCount = res.TotalCount
            });

        return StatusCode(response.StatusCode, response);

    }

    [Authorize(Roles= nameof(Roles.Admin))]
    [HttpGet("admin")]
    public async Task<ActionResult> GetAllActiveForAdmin([FromQuery] PagedQueryFilterViewModel request, CancellationToken ct)
    {

        var result = await sender.Send(new GetAllActiveCampaignsForAdminQuery(
            request.Page,
            request.PageSize,
            request.Search,
            request.CategoryId,
            request.Status,
            request.SortBy,
            request.Descending), ct);

        var response = ResultMapper.Map(result,
            res => new PagedResult<CampaignListForAdminResponseViewModel>()
            {
                Items = res.Items.Select(dto =>
                new CampaignListForAdminResponseViewModel(
                    dto.Id,
                    dto.TitleAr,
                    dto.TitleEn,
                    dto.DescriptionAr,
                    dto.DescriptionEn,
                    dto.GoalAmount.Amount,
                    dto.RaisedAmount.Amount,
                    dto.GoalAmount.Currency.ToString(),
                    dto.EndDate,
                    dto.CreatedAt,
                    dto.BannerFileName,
                    dto.Status.ToString(),
                    dto.RowVersion,
                    dto.CreatedByUserId,
                    dto.CategoryNameAr,
                    dto.CategoryNameEn)
                ).ToList(),
                PageNumber = res.PageNumber,
                PageSize = res.PageSize,
                TotalCount = res.TotalCount
            });

        return StatusCode(response.StatusCode, response);
    }

    [Authorize(Roles = nameof(Roles.Admin))]
    [HttpGet("success-stories/admin")]
    public async Task<ActionResult> GetAllSuccessForAdmin([FromQuery] PagedQueryFilterViewModel request,CancellationToken ct)
    {

        var result = await sender.Send(new GetAllSuccessCampaignForAdminQuery(
            request.Page,
            request.PageSize,
            request.Search,
            request.CategoryId,
            request.Status,
            request.SortBy,
            request.Descending), ct);

        var response = ResultMapper.Map(result,
            res => new PagedResult<CampaignListForAdminResponseViewModel>()
            {
                Items = res.Items.Select(dto =>
                new CampaignListForAdminResponseViewModel(
                    dto.Id,
                    dto.TitleAr,
                    dto.TitleEn,
                    dto.DescriptionAr,
                    dto.DescriptionEn,
                    dto.GoalAmount.Amount,
                    dto.RaisedAmount.Amount,
                    dto.GoalAmount.Currency.ToString(),
                    dto.EndDate,
                    dto.CreatedAt,
                    dto.BannerFileName,
                    dto.Status.ToString(),
                    dto.RowVersion,
                    dto.CreatedByUserId,
                    dto.CategoryNameAr,
                    dto.CategoryNameEn)
                ).ToList(),
                PageNumber = res.PageNumber,
                PageSize = res.PageSize,
                TotalCount = res.TotalCount
            });

        return StatusCode(response.StatusCode, response);
    }


    [Authorize(Roles = $"{nameof(Roles.Admin)},{nameof(Roles.CampaignManager)}")]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, UpdateCampaignRequestViewModel request, CancellationToken ct)
    {

        var result = await sender.Send(new UpdateCampaignCommand(
            id,
            request.TitleAr,
            request.TitleEn,
            request.DescriptionAr,
            request.DescriptionEn,
            request.GoalAmount,
            request.Currency,
            request.EndDate,
            request.CategoryId,
            request.BannerFileName,
            request.RowVersion
            ), ct);

        var response = ResultMapper.Map(result,
            successMessage: "Updated Successfully",
            StatusCodes.Status200OK);

        return StatusCode(response.StatusCode, response);
    }

    [Authorize(Roles = $"{nameof(Roles.Admin)},{nameof(Roles.CampaignManager)}")]
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken ct)
    {

        var result = await sender.Send(new DeleteCampaignCommand (id), ct);

        var response = ResultMapper.Map(result,
            successMessage: "Deleted Successfully",
            StatusCodes.Status204NoContent);

        return StatusCode(response.StatusCode, response);
    }

    [Authorize(Roles = nameof(Roles.CampaignManager))]
    [HttpGet("mine")]
    public async Task<ActionResult> Mine([FromQuery] PagedQueryFilterViewModel request, CancellationToken ct)
    {
        string language = ExtractAcceptLanguage();
        var result = await sender.Send(new OwnedCampaignsForManagerQuery(
            language,
            request.Page,
            request.PageSize,
            request.Search,
            request.CategoryId,
            request.Status,
            request.SortBy,
            request.Descending
        ), ct);

        var response = ResultMapper.Map(result,
            res => new PagedResult<OwnedCampaignInfoResponseViewModel>
            {
                Items = res.Items.Select(dto =>
                    new OwnedCampaignInfoResponseViewModel(
                        dto.Id,
                        dto.TitleAr,
                        dto.TitleEn,
                        dto.DescriptionAr,
                        dto.DescriptionEn,
                        dto.GoalAmount.Amount,
                        dto.RaisedAmount.Amount,
                        dto.Currency.ToString(),
                        dto.EndDate,
                        dto.CreatedAt,
                        dto.BannerFileName,
                        dto.Status.ToString(),
                        dto.RowVersion,
                        dto.CategoryNameAr,
                        dto.CategoryNameEn)
                ).ToList(),
                PageNumber = res.PageNumber,
                PageSize = res.PageSize,
                TotalCount = res.TotalCount
            },
            successStatusCode: StatusCodes.Status200OK);

        return StatusCode(response.StatusCode, response);
    }

    private string ExtractAcceptLanguage()
    {
        string? acceptLanguage = Request.Headers.AcceptLanguage.ToString();

        string language = string.IsNullOrEmpty(acceptLanguage) ?
            WebApplicationConstants.DefaultPreferredLanguage :
            acceptLanguage[..2];

        return language;
    }

}
