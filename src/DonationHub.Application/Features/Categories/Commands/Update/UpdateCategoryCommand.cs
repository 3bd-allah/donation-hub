using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Categories.Common;
using DonationHub.Application.Shared.Caching;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;

namespace DonationHub.Application.Features.Categories.Commands.Update;

public sealed record UpdateCategoryCommand(
    Guid Id,
    string NameAr,
    string NameEn,
    string DescriptionAr,
    string DescriptionEn) : ICommand<RequestResponse<UpdateCategoryResponseDto>>;

public sealed class UpdateCategoryCommandHandler(
    IBaseRepository<Category> categoryRepository,
    IBaseRepository<Campaign> campaignRepository,
    ICacheEvictions cacheEvictions)
    : ICommandHandler<UpdateCategoryCommand, RequestResponse<UpdateCategoryResponseDto>>
{
    public async Task<RequestResponse<UpdateCategoryResponseDto>> Handle(
        UpdateCategoryCommand request, 
        CancellationToken cancellationToken)
    {
        // check if there is any duplicate in names
        var isDuplicate = await categoryRepository.AnyAsync(c => c.Id != request.Id &&
                                                (c.NameAr == request.NameAr || c.NameEn == request.NameEn), 
                                                cancellationToken
                                            );
        if (isDuplicate)
            return CategoryErrors.DuplicateName;

        
        var category = await categoryRepository.GetByIdAsync(request.Id, cancellationToken);
        if (category is null)       
            return CategoryErrors.NotFound;

        var nameChanged = category.NameAr != request.NameAr || category.NameEn != request.NameEn;

        // update entity
        category.Update(request.NameAr, request.NameEn, request.DescriptionAr, request.DescriptionEn);

        cacheEvictions.Group(CacheGroups.Categories);

        if (nameChanged)
        {
            cacheEvictions.Group(CacheGroups.CampaignLists);

            var campaignsIDs = await campaignRepository.GetAllAsync(
                c => c.CategoryId == request.Id,
                c => c.Id,
                cancellationToken);

            foreach (var id in campaignsIDs)
            {
                foreach (var key in CacheKeys.CampaignDetailsForAllLanguages(id))
                    cacheEvictions.Key(key);
            }
        }

        var updateCategoryResponse = new UpdateCategoryResponseDto(
            category.NameAr,
            category.NameEn,
            category.DescriptionAr,
            category.DescriptionEn);
        return updateCategoryResponse;

    }
}