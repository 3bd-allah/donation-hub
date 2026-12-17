using FluentValidation;

namespace DonationHub.Application.Features.Donations.Queries.GetAllForAdmin;

public sealed class GetAllDonationsForAdminQueryValidator : AbstractValidator<GetAllDonationsForAdminQuery>
{
    public GetAllDonationsForAdminQueryValidator()
    {
        RuleFor(x => x)
            .Must(x => !x.From.HasValue || !x.To.HasValue || x.From <= x.To)
            .WithName("From")
            .WithMessage("From must be earlier than or equal to To.");
    }
}
