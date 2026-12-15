using DonationHub.Domain.Exceptions;

namespace DonationHub.Api.Exceptions;

public class ApiExceptions
{
    public static ApiException UnAuthorizedException =>
        new("User.Unauthorized", "No authenticated user in the current context.", ExceptionType.Unauthorized);
}