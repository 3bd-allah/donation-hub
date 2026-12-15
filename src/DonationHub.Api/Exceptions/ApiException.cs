using DonationHub.Domain.Exceptions;
using DonationHub.Domain.Primitives;

namespace DonationHub.Api.Exceptions;

public class ApiException(string code, string title, ExceptionType exceptionType) : BaseException(title)
{
    public override string Code { get; init; } = code;
    public override ExceptionType ExceptionType { get; init; } = exceptionType;
}
