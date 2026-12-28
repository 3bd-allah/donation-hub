using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Categories.Common;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;
using MediatR;

namespace DonationHub.Application.Features.Categories.Queries.GetById;

public sealed record GetCategoryByIdForAdminQuery(Guid Id) : IQuery<RequestResponse<CategoryItemForAdminDto>>;


public sealed class GetCategoryByIdForAdminQueryHandler ( IBaseRepository<Category> repository )
    : IQueryHandler<GetCategoryByIdForAdminQuery, RequestResponse<CategoryItemForAdminDto>>
{
    public async Task<RequestResponse<CategoryItemForAdminDto>> Handle(GetCategoryByIdForAdminQuery request, CancellationToken cancellationToken)
    {
        
        var category = await repository.FirstOrDefaultAsync(
            ct => ct.Id == request.Id,
            ct => new CategoryItemForAdminDto(
                ct.Id,
                ct.NameAr,
                ct.NameEn,
                ct.DescriptionAr!,
                ct.DescriptionEn!,
                ct.CreatedAt,
                Campaigns: ct.Campaigns.Select(c =>
                new CampaignInCategoryItemForAdminDto(
                    c.Id,
                    c.TitleAr,
                    c.TitleEn,
                    c.DescriptionAr,
                    c.DescriptionEn,
                    c.Status)).ToList()), 
            cancellationToken,
            noTracking: true);


        if (category is null)
            return CategoryErrors.NotFound;

        return category;
    }
}
