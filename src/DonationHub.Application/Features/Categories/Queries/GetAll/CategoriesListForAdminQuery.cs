using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Categories.Common;
using DonationHub.Application.Shared.Caching;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;

namespace DonationHub.Application.Features.Categories.Queries.GetAll;

public sealed record CategoriesListForAdminQuery : IQuery<RequestResponse<List<CategoryForAdminDto>>>;

public sealed class CategoriesListForAdminQueryHandler (
    IBaseRepository<Category> repository,
    ICacheService cache)
    : IQueryHandler<CategoriesListForAdminQuery, RequestResponse<List<CategoryForAdminDto>>>
{
    public async Task<RequestResponse<List<CategoryForAdminDto>>> Handle(CategoriesListForAdminQuery request, CancellationToken cancellationToken)
    {
        var categories = await cache.GetOrCreateAsync(
            CacheKeys.CategoriesListForAdmin(),
            async ct => await repository.GetAllAsync(null,
                c => new CategoryForAdminDto(c.Id,
                c.NameAr,
                c.NameEn,
                c.DescriptionAr!,
                c.DescriptionEn!,
                c.CreatedAt), ct),
            group: CacheGroups.Categories,
            cancellationToken: cancellationToken);

        if (categories is null)
            return CategoryErrors.NotFound;

        return categories;
    }
}
