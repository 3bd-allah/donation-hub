using DonationHub.Domain.Constants;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Shared.Helpers;

public static class Helpers
{
    public static string GetPreferredLanguage(string language)
    {
        string preferredLanguage = Enum.TryParse(language, out PreferredLanguage acceptLanguage) ?
            acceptLanguage.ToString() :
            WebApplicationConstants.DefaultPreferredLanguage;

        return preferredLanguage;
    }
}
