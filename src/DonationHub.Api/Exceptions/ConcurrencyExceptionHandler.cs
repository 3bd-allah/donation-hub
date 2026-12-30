using DonationHub.Application.Features.Campaigns.Common;
using DonationHub.Application.Resources;
using DonationHub.Domain.Entities;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace DonationHub.Api.Exceptions;

// Two requests can pass the rowVersion check together. The database then rejects the second save, and only an exception reports it.
public sealed class ConcurrencyExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IStringLocalizer<SharedResource> localizer) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // Everything else goes on to GlobalExceptionHandler.
        if (exception is not DbUpdateConcurrencyException concurrencyException ||
            !concurrencyException.Entries.Any(entry => entry.Entity is Campaign))
            return false;

        var code = CampaignErrors.ConcurrencyConflict.Code;

        var problemDetails = new ProblemDetails
        {
            Title = localizer[code],
            Status = StatusCodes.Status409Conflict,
        };
        problemDetails.Extensions["code"] = code;

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        await problemDetailsService.WriteAsync(new ProblemDetailsContext()
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        });

        return true;
    }
}
