using DonationHub.Application.Resources;
using DonationHub.Application.Shared.Validation;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace DonationHub.Application.Features.Authentication.Logout;

public sealed class LogoutOrchestratorValidator : AbstractValidator<LogoutOrchestrator>
{
    public LogoutOrchestratorValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.RefreshToken)
            .ApplyRefreshTokenRules(localizer);
    }
}
