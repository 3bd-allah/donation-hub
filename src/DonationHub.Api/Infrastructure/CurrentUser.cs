using DonationHub.Api.Exceptions;
using DonationHub.Api.Extensions;
using DonationHub.Application.Abstractions.Authentication;
using System.Security.Claims;

namespace DonationHub.Api.Infrastructure;

internal sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid UserId => accessor.HttpContext?.User.GetUserId() ??
                throw ApiExceptions.UnAuthorizedException; 
        
    ClaimsPrincipal ICurrentUser.CurrentUser => accessor.HttpContext?.User ??
        throw ApiExceptions.UnAuthorizedException;

}
