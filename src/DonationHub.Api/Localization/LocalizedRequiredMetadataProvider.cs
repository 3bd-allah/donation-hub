using DonationHub.Application.Resources;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using System.ComponentModel.DataAnnotations;

namespace DonationHub.Api.Localization;

// MVC adds [Required] to non-nullable properties by itself. Without an ErrorMessage that attribute
// is never localized, so this gives it a key that AddDataAnnotationsLocalization can look up.
public sealed class LocalizedRequiredMetadataProvider : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        foreach (var required in context.ValidationMetadata.ValidatorMetadata.OfType<RequiredAttribute>())
        {
            if (required.ErrorMessage is null && required.ErrorMessageResourceName is null)
                required.ErrorMessage = MessageKeys.Common.FieldRequired;
        }
    }
}
