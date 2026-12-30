using DonationHub.Api.Localization;
using DonationHub.Application.Resources;
using DonationHub.Domain.Exceptions;
using DonationHub.Domain.Primitives;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace DonationHub.Api.Exceptions;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IStringLocalizer<SharedResource> localizer,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {

        var problemDetails = MapExceptionToProblemDetails(exception);

        // ASP.NET Core does not log an exception that a handler has handled, so server errors are logged here.
        if (problemDetails.Status >= StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception. TraceId: {TraceId}", httpContext.TraceIdentifier);

        httpContext.Response.StatusCode = problemDetails.Status!.Value;
        await problemDetailsService.WriteAsync(new ProblemDetailsContext()
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        });

        return true;
    }

    private ProblemDetails MapExceptionToProblemDetails(Exception exception)
    {
        if(exception is BaseException)
        {
            (int status, string message, string code) = MapException(exception);


            var problemDetails = new ProblemDetails
            {
                Title = localizer.GetTextOrDefault(code, message),
                Status = status,
            };
            problemDetails.Extensions["code"] = code;
            return problemDetails;
        }
        else
        {
            // The exception message can contain internal details, so it goes to the log and never to the client.
            var problemDetails = new ProblemDetails
            {
                Title = localizer[MessageKeys.Common.Unexpected],
                Status = StatusCodes.Status500InternalServerError,
            };
            problemDetails.Extensions["code"] = MessageKeys.Common.Unexpected;
            return problemDetails;
        }
    }

    private (int status, string title, string code) MapException(Exception exception)
    {
        var baseException = (BaseException)exception;
        return baseException.ExceptionType switch
        {
            ExceptionType.Validation => (StatusCodes.Status400BadRequest, baseException.Message, baseException.Code),
            ExceptionType.Conflict => (StatusCodes.Status409Conflict, baseException.Message, baseException.Code),
            ExceptionType.NotFound => (StatusCodes.Status404NotFound, baseException.Message, baseException.Code),
            ExceptionType.UnprocessableEntity => (StatusCodes.Status422UnprocessableEntity, baseException.Message, baseException.Code),
            ExceptionType.Failure => (StatusCodes.Status500InternalServerError, baseException.Message, baseException.Code),
            ExceptionType.Unauthorized => (StatusCodes.Status401Unauthorized, baseException.Message, baseException.Code),
            _=> (500, localizer[MessageKeys.Common.Unexpected], MessageKeys.Common.Unexpected)
        };
    }
}
