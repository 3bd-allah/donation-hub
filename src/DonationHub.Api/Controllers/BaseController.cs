using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace DonationHub.Api.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiversion}/[controller]")]
public abstract class BaseController : ControllerBase
{
    
}
