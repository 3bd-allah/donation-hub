using Microsoft.Extensions.Localization;

namespace DonationHub.Api.Localization;

public static class StringLocalizerExtensions
{
    // The fallback keeps a readable message when a new error code has no text in the .resx files yet.
    public static string GetTextOrDefault(this IStringLocalizer localizer, string key, string fallback)
    {
        if (string.IsNullOrEmpty(key))
            return fallback;

        var text = localizer[key];
        return text.ResourceNotFound ? fallback : text.Value;
    }
}
