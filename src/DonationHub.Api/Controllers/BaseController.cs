using Asp.Versioning;
using DonationHub.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace DonationHub.Api.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiversion}/[controller]")]
public abstract class BaseController : ControllerBase
{
    protected string ExtractAcceptLanguage()
    {
        string acceptLanguage = Request.Headers.AcceptLanguage.ToString();

        return string.IsNullOrEmpty(acceptLanguage) || acceptLanguage.Length < 2
            ? WebApplicationConstants.DefaultPreferredLanguage
            : acceptLanguage[..2];
    }
}
