using DonationHub.Application.Resources;
using DonationHub.Application.Shared.Validation;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace DonationHub.Application.Features.RefreshTokens.Orchestrators.Refresh;

public sealed class RotateRefreshTokenOrchestratorValidator : AbstractValidator<RotateRefreshTokenOrchestrator>
{
    public RotateRefreshTokenOrchestratorValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.RefreshToken)
            .ApplyRefreshTokenRules(localizer);
    }
}
