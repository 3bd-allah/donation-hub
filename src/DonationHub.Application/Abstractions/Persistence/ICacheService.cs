namespace DonationHub.Application.Abstractions.Persistence;

public interface ICacheService
{
    Task<T?> GetOrCreateAsync<T>(
        string cacheKey,
        Func<CancellationToken, Task<T?>> factory,
        CacheEntrySettings? settings = null,
        string? group = null,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(string cacheKey, CancellationToken cancellationToken = default);

    Task InvalidateGroupAsync(string group, CancellationToken cancellationToken = default);
}

public sealed record CacheEntrySettings(TimeSpan AbsoluteExpiration, TimeSpan? SlidingExpiration = null);
