using DonationHub.Api.Shared;
using DonationHub.Application.Shared.ResultPattern;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DonationHub.Api.Filters;

// Turns a failed EndpointResponse into RFC 9457 ProblemDetails. Successful responses pass through unchanged.
public sealed class ProblemDetailsResultFilter(ProblemDetailsFactory factory) : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is ObjectResult { Value: EndpointResponse { Success: false, Errors: { Count: > 0 } errors } failure })
        {
            var problem = errors[0].Type == nameof(ErrorType.Validation)
                ? CreateValidationProblem(context.HttpContext, failure.StatusCode, errors)
                : CreateProblem(context.HttpContext, failure.StatusCode, errors[0]);

            context.Result = new ObjectResult(problem) { StatusCode = failure.StatusCode };
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }

    private ProblemDetails CreateProblem(HttpContext httpContext, int statusCode, EndpointError error)
    {
        var problem = factory.CreateProblemDetails(httpContext, statusCode);

        // Set after creation: CustomizeProblemDetails gives every 401 and 403 a general title and code.
        problem.Title = error.Description;
        problem.Extensions["code"] = error.Code;

        return problem;
    }

    // CustomizeProblemDetails adds the title and the code.
    private ValidationProblemDetails CreateValidationProblem(
        HttpContext httpContext,
        int statusCode,
        IReadOnlyList<EndpointError> errors)
    {
        var modelState = new ModelStateDictionary();

        foreach (var error in errors)
            modelState.AddModelError(error.Field ?? string.Empty, error.Description);

        return factory.CreateValidationProblemDetails(httpContext, modelState, statusCode);
    }
}
