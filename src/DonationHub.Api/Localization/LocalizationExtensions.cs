using DonationHub.Api.Shared;
using DonationHub.Application.Resources;
using DonationHub.Domain.Constants;
using DonationHub.Domain.Enums;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Localization;

namespace DonationHub.Api.Localization;

public static class LocalizationExtensions
{
    public static IServiceCollection AddApiLocalization(this IServiceCollection services)
    {
        // No ResourcesPath: SharedResource already lives in the Resources namespace.
        services.AddLocalization();
        services.AddScoped<ResultMapper>();

        services.Configure<RequestLocalizationOptions>(options =>
        {
            var cultures = Enum.GetNames<PreferredLanguage>();

            options.SetDefaultCulture(WebApplicationConstants.DefaultPreferredLanguage)
                .AddSupportedCultures(cultures)
                .AddSupportedUICultures(cultures);

            // Only Accept-Language decides, so the default query string and cookie providers are removed.
            options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()];
        });

        // [ApiController] rejects missing or malformed input before FluentValidation runs,
        // so those framework messages need the same resource file.
        services.AddOptions<MvcOptions>()
            .Configure<IStringLocalizer<SharedResource>>((options, localizer) =>
            {
                options.ModelMetadataDetailsProviders.Add(new LocalizedRequiredMetadataProvider());

                var messages = options.ModelBindingMessageProvider;
                messages.SetValueMustNotBeNullAccessor(value => localizer[MessageKeys.Common.InvalidValue, value]);
                messages.SetValueIsInvalidAccessor(value => localizer[MessageKeys.Common.InvalidValue, value]);
                messages.SetAttemptedValueIsInvalidAccessor((value, _) => localizer[MessageKeys.Common.InvalidValue, value]);
                messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => localizer[MessageKeys.Common.InvalidValue, value]);
                messages.SetMissingRequestBodyRequiredValueAccessor(() => localizer[MessageKeys.Common.InvalidFormat]);
            });

        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var http = context.HttpContext;
                var modelState = context.ModelState;
                var jsonKeys = modelState.Keys.Where(key => key.Length == 0 || key.StartsWith('$')).ToList();

                if (jsonKeys.Count > 0)
                {
                    var localizer = http.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

                    modelState.Clear();   // also removes "The request field is required."
                    foreach (var key in jsonKeys)
                        modelState.AddModelError(key.TrimStart('$', '.'), localizer[MessageKeys.Common.InvalidFormat]);
                }

                var factory = http.RequestServices.GetRequiredService<ProblemDetailsFactory>();
                return new BadRequestObjectResult(factory.CreateValidationProblemDetails(http, modelState));
            };
        });

        return services;
    }
}
