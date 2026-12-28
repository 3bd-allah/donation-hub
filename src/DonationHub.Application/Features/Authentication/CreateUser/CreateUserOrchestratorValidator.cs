using DonationHub.Application.Resources;
using DonationHub.Application.Shared.Validation;
using DonationHub.Domain.Enums;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace DonationHub.Application.Features.Authentication.CreateUser;

public sealed class CreateUserOrchestratorValidator : AbstractValidator<CreateUserOrchestrator>
{

    public CreateUserOrchestratorValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.Email)
           .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.EmailRequired])
           .MaximumLength(256).WithMessage(_ => localizer[MessageKeys.Validation.EmailMaxLength])
           .EmailAddress().WithMessage(_ => localizer[MessageKeys.Validation.EmailInvalid]);

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.FullNameRequired]);

        RuleFor(x => x.Password)
            .ApplyPasswordRules(localizer);
            
        RuleFor(x => x.ConfirmPassword)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.ConfirmPasswordRequired])
            .Equal(x => x.Password).WithMessage(_ => localizer[MessageKeys.Validation.ConfirmPasswordMismatch]);

        RuleFor(x => x.Role)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.RoleRequired])
            .IsEnumName(typeof(Roles), false).WithMessage(_ => localizer[MessageKeys.Validation.RoleInvalid]);

        RuleFor(x => x.PreferredLanguage)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.PreferredLanguageRequired])
            .IsEnumName(typeof(PreferredLanguage), false).WithMessage(_ => localizer[MessageKeys.Validation.PreferredLanguageInvalid]);
    }

}
