using DonationHub.Application.Resources;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace DonationHub.Application.Features.Donations.Queries.GetAllForAdmin;

public sealed class GetAllDonationsForAdminQueryValidator : AbstractValidator<GetAllDonationsForAdminQuery>
{
    public GetAllDonationsForAdminQueryValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x)
            .Must(x => !x.From.HasValue || !x.To.HasValue || x.From <= x.To)
            .WithName("From")
            .WithMessage(_ => localizer[MessageKeys.Validation.DateRangeInvalid]);
    }
}
