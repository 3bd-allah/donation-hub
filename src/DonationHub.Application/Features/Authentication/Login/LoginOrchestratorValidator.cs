using DonationHub.Application.Resources;
using DonationHub.Application.Shared.Validation;
using DonationHub.Domain.Constants;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace DonationHub.Application.Features.Authentication.Login;

public sealed class LoginOrchestratorValidator : AbstractValidator<LoginOrchestrator>
{
    public LoginOrchestratorValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.EmailRequired])
            .EmailAddress().WithMessage(_ => localizer[MessageKeys.Validation.EmailInvalid]);

        RuleFor(x => x.Password)
            .ApplyPasswordRules(localizer);
    }
}
