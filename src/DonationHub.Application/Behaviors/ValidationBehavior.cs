using DonationHub.Application.Shared.ResultPattern;
using FluentValidation;
using MediatR;

namespace DonationHub.Application.Behaviors;

// this behavior will apply for every command - query and transaction 
public class ValidationBehavior<TRequest, TResponse>( IEnumerable<IValidator<TRequest>> validators ) 
    : IPipelineBehavior<TRequest, TResponse> 
    where TRequest : IRequest<TResponse>
    where TResponse : RequestResponse, IRequestResponse<TResponse>
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);

            var result = await Task.WhenAll(
                        validators.Select(async v => await
                        v.ValidateAsync(context, cancellationToken)));

            var failures = result.SelectMany(r => r.Errors)
                .Where(f => f is not null)
                .Select( f => Error.Validation("Validation.Failed", f.ErrorMessage, f.PropertyName))
                .ToArray();

            if (failures.Length > 0)
            {
               return TResponse.Fail(failures);
            }
        }
        return await next(cancellationToken);
    }
}
