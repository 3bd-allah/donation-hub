using DonationHub.Application.Resources;
using DonationHub.Application.Shared.Validation;
using DonationHub.Domain.Constants;
using DonationHub.Domain.Enums;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace DonationHub.Application.Features.Users.Commands.CreateUser;

public sealed class CreateNewUserCommandValidator : AbstractValidator<CreateNewUserCommand>
{
    public CreateNewUserCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.Email)
           .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.EmailRequired])
           .MaximumLength(256).WithMessage(_ => localizer[MessageKeys.Validation.EmailMaxLength])
           .EmailAddress().WithMessage(_ => localizer[MessageKeys.Validation.EmailInvalid]);

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.FullNameRequired]);

        RuleFor(x => x.Password)
            .ApplyPasswordRules(localizer);

        RuleFor(x => x.Role)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.RoleRequired]);

        RuleFor(x => x.PreferredLanguage)
            .NotEmpty().WithMessage(_ => localizer[MessageKeys.Validation.PreferredLanguageRequired])
            .IsEnumName(typeof(PreferredLanguage)).WithMessage(_ => localizer[MessageKeys.Validation.PreferredLanguageInvalid]);
    }
}
