using DonationHub.Application.Resources;
using DonationHub.Application.Shared.Validation;
using DonationHub.Domain.Constants;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace DonationHub.Application.Features.Authentication.Register;

public class RegisterOrchestratorValidator : AbstractValidator<RegisterOrchestrator>
{
    public RegisterOrchestratorValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.EmailRequired])
            .MaximumLength(256).WithMessage(_ => localizer[MessageKeys.Validation.EmailMaxLength])
            .EmailAddress().WithMessage(_ => localizer[MessageKeys.Validation.EmailInvalid]);

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.FullNameRequired])
            .MaximumLength(100).WithMessage(_ => localizer[MessageKeys.Validation.FullNameMaxLength]);

        RuleFor(x => x.Password)
            .ApplyPasswordRules(localizer);

        RuleFor(x => x.ConfirmPassword)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.ConfirmPasswordRequired])
            .Equal(x => x.Password).WithMessage(_ => localizer[MessageKeys.Validation.ConfirmPasswordMismatch]);
    }
}