using DonationHub.Application.Resources;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace DonationHub.Application.Features.Categories.Commands.Update;

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.NameAr)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.NameArRequired])
            .MinimumLength(5).WithMessage(_ => localizer[MessageKeys.Validation.NameArMinLength])
            .MaximumLength(100).WithMessage(_ => localizer[MessageKeys.Validation.NameArMaxLength]);

        RuleFor(x => x.NameEn)
           .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.NameEnRequired])
           .MinimumLength(5).WithMessage(_ => localizer[MessageKeys.Validation.NameEnMinLength])
           .MaximumLength(100).WithMessage(_ => localizer[MessageKeys.Validation.NameEnMaxLength]);

        RuleFor(x => x.DescriptionAr)
            .MaximumLength(200).WithMessage(_ => localizer[MessageKeys.Validation.DescriptionArMaxLength]);

        RuleFor(x => x.DescriptionEn)                                   
            .MaximumLength(200).WithMessage(_ => localizer[MessageKeys.Validation.DescriptionEnMaxLength]);
    }
}
