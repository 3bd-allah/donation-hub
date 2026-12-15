using System.Security.Claims;

namespace DonationHub.Application.Abstractions.Authentication;

public interface ICurrentUser
{
    Guid UserId { get; }

    ClaimsPrincipal CurrentUser { get; } 
}
