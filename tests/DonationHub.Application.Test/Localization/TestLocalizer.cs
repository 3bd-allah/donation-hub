using DonationHub.Application.Resources;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DonationHub.Application.Test.Localization;

// The real localizer over the real .resx files, so tests fail when a text is missing.
public static class TestLocalizer
{
    public static IStringLocalizer<SharedResource> Create() =>
        new StringLocalizer<SharedResource>(new ResourceManagerStringLocalizerFactory(
            Microsoft.Extensions.Options.Options.Create(new LocalizationOptions()),
            NullLoggerFactory.Instance));
}
