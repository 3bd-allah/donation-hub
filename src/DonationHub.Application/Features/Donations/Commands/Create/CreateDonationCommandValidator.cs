using FluentValidation;

namespace DonationHub.Application.Features.Donations.Commands.Create;

public sealed class CreateDonationCommandValidator : AbstractValidator<CreateDonationCommand>
{
    public CreateDonationCommandValidator()
    {
        RuleFor(x => x.CampaignId)
            .NotEmpty().WithMessage("Campaign Id is required.");

        RuleFor(x => x.Amount)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true)
            .WithMessage("Amount cannot have more than 2 decimal places.");
    }
}
