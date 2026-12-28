using Asp.Versioning;
using DonationHub.Api.Shared;
using DonationHub.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace DonationHub.Api.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiversion}/[controller]")]
public abstract class BaseController : ControllerBase
{
    protected ResultMapper ResultMapper =>
        HttpContext.RequestServices.GetRequiredService<ResultMapper>();

    // UseRequestLocalization sets this culture. It is the only source of the request language.
    protected PreferredLanguage RequestLanguage =>
        Enum.Parse<PreferredLanguage>(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
}
