using DonationHub.Application.Resources;
using DonationHub.Domain.Enums;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace DonationHub.Application.Features.Campaigns.Commands.Create;

public sealed class CreateCampaignCommandValidator : AbstractValidator<CreateCampaignCommand>
{
    public CreateCampaignCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.TitleAr)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.TitleArRequired])
            .MaximumLength(100).WithMessage(_ => localizer[MessageKeys.Validation.TitleArMaxLength]);

        RuleFor(x => x.TitleEn)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.TitleEnRequired])
            .MaximumLength(100).WithMessage(_ => localizer[MessageKeys.Validation.TitleEnMaxLength]);

        RuleFor(x => x.DescriptionAr)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.DescriptionArRequired])
            .MaximumLength(500).WithMessage(_ => localizer[MessageKeys.Validation.DescriptionArMaxLength]);

        RuleFor(x => x.DescriptionEn)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.DescriptionEnRequired])
            .MaximumLength(500).WithMessage(_ => localizer[MessageKeys.Validation.DescriptionEnMaxLength]);

        RuleFor(x => x.GoalAmount)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.GoalAmountRequired])
            .GreaterThan(0).WithMessage(_ => localizer[MessageKeys.Validation.GoalAmountGreaterThanZero]);

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.CurrencyRequired])
            .IsEnumName(typeof(Currency)).WithMessage(_ => localizer[MessageKeys.Validation.CurrencyInvalid]);

        RuleFor(x => x.EndDate)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.EndDateRequired]);

        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.CategoryIdRequired]);

        RuleFor(x => x.BannerFileName)
            .MaximumLength(100).WithMessage(_ => localizer[MessageKeys.Validation.BannerFileNameMaxLength]);

    }
}
