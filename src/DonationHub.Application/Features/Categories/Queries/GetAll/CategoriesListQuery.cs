using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Categories.Common;
using DonationHub.Application.Shared.Caching;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Categories.Queries.GetAll;

public sealed record CategoriesListQuery(PreferredLanguage Language) : IQuery<RequestResponse<List<CategoryDto>>>;

public sealed class CategoriesListQueryHandler (
    IBaseRepository<Category> repository,
    ICacheService cache)
    : IQueryHandler<CategoriesListQuery, RequestResponse<List<CategoryDto>>>
{
    public async Task<RequestResponse<List<CategoryDto>>> Handle(CategoriesListQuery request, CancellationToken cancellationToken)
    {
        bool isEnglish = request.Language == PreferredLanguage.en;

        var categories = await cache.GetOrCreateAsync(
            CacheKeys.CategoriesList(request),
            async ct => await repository.GetAllAsync(null,
                c => new CategoryDto(c.Id,
                isEnglish ? c.NameEn : c.NameAr,
                isEnglish ? c.DescriptionEn : c.DescriptionAr,
                c.CreatedAt), ct),
            group: CacheGroups.Categories,
            cancellationToken: cancellationToken);

        if (categories is null)
            return CategoryErrors.NotFound;

        return categories;
    }
}