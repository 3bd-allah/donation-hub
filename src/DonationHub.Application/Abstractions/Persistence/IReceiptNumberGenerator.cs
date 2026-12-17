namespace DonationHub.Application.Abstractions.Persistence;

public interface IReceiptNumberGenerator
{
    Task<string> NextAsync(DateTimeOffset utcNow, CancellationToken cancellationToken = default);
}
