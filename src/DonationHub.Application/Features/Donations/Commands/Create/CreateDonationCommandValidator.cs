using DonationHub.Application.Resources;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace DonationHub.Application.Features.Donations.Commands.Create;

public sealed class CreateDonationCommandValidator : AbstractValidator<CreateDonationCommand>
{
    public CreateDonationCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.CampaignId)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.CampaignIdRequired]);

        RuleFor(x => x.Amount)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true)
            .WithMessage(_ => localizer[MessageKeys.Validation.AmountPrecision]);
    }
}
