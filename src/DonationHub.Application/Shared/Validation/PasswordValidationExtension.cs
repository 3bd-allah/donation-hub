using DonationHub.Application.Resources;
using DonationHub.Domain.Constants;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace DonationHub.Application.Shared.Validation;

public static class PasswordValidationExtension 
{

    public static IRuleBuilderOptions<T, string> ApplyPasswordRules<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        IStringLocalizer<SharedResource> localizer)
    {
        return ruleBuilder.NotEmpty()
            .WithMessage(_ => localizer[MessageKeys.Validation.PasswordRequired])

            // options.Password.RequiredLength = WebApplicationConstants.PasswordMinimumLength;
            .MinimumLength(WebApplicationConstants.PasswordMinimumLength)
            .WithMessage(_ => localizer[MessageKeys.Validation.PasswordMinLength])

            // options.Password.RequireUppercase = true;
            .Matches("[A-Z]")
            .WithMessage(_ => localizer[MessageKeys.Validation.PasswordUppercase])

            // options.Password.RequireLowercase = true;
            .Matches("[a-z]")
            .WithMessage(_ => localizer[MessageKeys.Validation.PasswordLowercase])

            // options.Password.RequireDigit = true;
            .Matches("[0-9]") // or @"\d"
            .WithMessage(_ => localizer[MessageKeys.Validation.PasswordDigit])

            // options.Password.RequiredUniqueChars = 1;
            .Matches(@"[!@#$%^&*(),.?""':{}|<>]")
            .WithMessage(_ => localizer[MessageKeys.Validation.PasswordSpecialCharacter]);
    }
}
