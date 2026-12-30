using DonationHub.Application.Resources;
using FluentValidation;
using Microsoft.Extensions.Localization;
using System.Buffers.Text;

namespace DonationHub.Application.Shared.Validation;

public static class RefreshTokenValidationExtension
{
    // Rejects text that cannot be one of our tokens before a transaction or a query is started.
    public static IRuleBuilderOptions<T, string> ApplyRefreshTokenRules<T>(
        this IRuleBuilderInitial<T, string> ruleBuilder,
        IStringLocalizer<SharedResource> localizer) =>
        ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.RefreshTokenRequired])
            .Must(token => Base64.IsValid(token)).WithMessage(_ => localizer[MessageKeys.Validation.RefreshTokenInvalid]);
}
