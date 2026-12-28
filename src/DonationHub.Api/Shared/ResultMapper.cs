using DonationHub.Api.Localization;
using DonationHub.Application.Resources;
using DonationHub.Application.Shared.ResultPattern;
using Microsoft.Extensions.Localization;

namespace DonationHub.Api.Shared;

// Results carry codes and keys. They become text here, in the language of the request.
public sealed class ResultMapper(IStringLocalizer<SharedResource> localizer)
{
    private static int MapStatusCode(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.Failure => StatusCodes.Status500InternalServerError,
        ErrorType.PayloadTooLarge => StatusCodes.Status413PayloadTooLarge,
        ErrorType.UnprocessableEntity =>  StatusCodes.Status422UnprocessableEntity,
        ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
        _ => StatusCodes.Status500InternalServerError
    };

    private static int GetFailureStatusCode(IReadOnlyList<Error> errors)
    {
        if (errors.Count == 0)
            throw new InvalidOperationException(
            "A failed result must contain an error.");

        if (errors.Count > 1 &&
            errors.Any(e => e.Type != ErrorType.Validation))
            throw new InvalidOperationException("Only validation errors may be aggregated.");

        return MapStatusCode(errors[0].Type);
    }

    private EndpointError[] MapErrors(IReadOnlyList<Error> errors)
        => errors.Select(e => new EndpointError(
                    Code: e.Code,
                    Description: Describe(e),
                    Type: e.Type.ToString(),
                    Field: e.Field))
                .ToArray();

    // Validation errors share one code, and FluentValidation has already localized their text.
    private string Describe(Error error)
        => error.Type == ErrorType.Validation
            ? error.Description
            : localizer.GetTextOrDefault(error.Code, error.Description);

    private string SuccessText(string key)
        => string.IsNullOrEmpty(key) ? key : localizer[key];


    public EndpointResponse Map(
        RequestResponse result,
        string successMessageKey = "", 
        int successStatusCode = 200)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.Success)
            return EndpointResponse.OK(successStatusCode, SuccessText(successMessageKey));

        return EndpointResponse.Fail(
            statusCode: GetFailureStatusCode(result.Errors),
            msg: localizer[MessageKeys.Common.RequestFailed],
            errors: MapErrors(result.Errors));
    }


    public EndpointResponse<TDestination> Map<TSource, TDestination>(
        RequestResponse<TSource> result,
        Func<TSource, TDestination> mapData,
        string successMessageKey = "",
        int successStatusCode = 200)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(mapData);
        if (result.Success)
        {
            var data = mapData(result.Data);
            return EndpointResponse<TDestination>.OK(data, successStatusCode, SuccessText(successMessageKey));
        }

        return EndpointResponse<TDestination>.Fail(
            statusCode: GetFailureStatusCode(result.Errors),
            msg: localizer[MessageKeys.Common.RequestFailed],
            errors: MapErrors(result.Errors));
    }
}
