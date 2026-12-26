using DonationHub.Application.Abstractions.Messaging;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Shared.ResultPattern;
using MediatR;

namespace DonationHub.Application.Behaviors;

public sealed class CacheEvictionBehavior<TRequest, TResponse>(
    ICacheEvictions evictions,
    ITransactionContext transactionContext) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ICommand<TResponse>
    where TResponse : RequestResponse
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var response = await next(cancellationToken);

        if (response.Success && !transactionContext.HasTransactionContext)
            await evictions.RunAsync();

        return response;
    }
}
