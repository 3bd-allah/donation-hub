using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Categories.Common;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using MediatR;

namespace DonationHub.Application.Features.Categories.Queries.GetById;

public sealed record GetCategoryByIdQuery(Guid Id, PreferredLanguage Language) : IQuery<RequestResponse<CategoryItemDto>>;


public sealed class GetCategoryByIdQueryHandler ( IBaseRepository<Category> repository )
    : IQueryHandler<GetCategoryByIdQuery, RequestResponse<CategoryItemDto>>
{
    public async Task<RequestResponse<CategoryItemDto>> Handle(GetCategoryByIdQuery request, CancellationToken cancellationToken)
    {
        bool isEnglish = request.Language == PreferredLanguage.en;

        var category = await repository.FirstOrDefaultAsync(
            ct => ct.Id == request.Id,
            ct => new CategoryItemDto(
                ct.Id,
                isEnglish ? ct.NameEn : ct.NameAr,
                isEnglish ? ct.DescriptionEn : ct.DescriptionAr,
                ct.CreatedAt,
                Campaigns: ct.Campaigns.Select(c =>
                new CampaignInCategoryItemDto(
                    c.Id,
                    isEnglish ? c.TitleEn : c.TitleAr,
                    isEnglish ? c.DescriptionEn : c.DescriptionAr,
                    c.Status)).ToList()), 
            cancellationToken,
            noTracking: true);


        if (category is null)
            return CategoryErrors.NotFound;

        return category;
    }
}