using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Options;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;

namespace DonationHub.Infrastructure.Persistence.Cache;

public sealed class CacheService(
    IDistributedCache cache,
    IOptions<CacheOptions> cacheOptions) : ICacheService
{
    private const string GroupVersionPrefix = "cache-group-version";

    public async Task<T?> GetOrCreateAsync<T>(
        string cacheKey,
        Func<CancellationToken, Task<T?>> factory,
        CacheEntrySettings? settings = null,
        string? group = null,
        CancellationToken cancellationToken = default)
    {
        var key = await BuildKeyAsync(cacheKey, group, cancellationToken);

        return await cache.GetOrSetAsync(
                key, 
                factory, 
                settings ?? cacheOptions.Value.ToSettings(), 
                cancellationToken);
    }

    public Task RemoveAsync(string cacheKey, CancellationToken cancellationToken = default) =>
        cache.RemoveAsync(cacheKey, cancellationToken);

    public Task InvalidateGroupAsync(string group, CancellationToken cancellationToken = default) =>
        cache.SetAsync(GroupVersionKey(group), NewVersion(), settings: null, cancellationToken);

    private async ValueTask<string> BuildKeyAsync(string cacheKey, string? group, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(group))
            return cacheKey;

        return $"{group}:v={await GetGroupVersionAsync(group, cancellationToken)}:{cacheKey}";
    }

    private async ValueTask<string> GetGroupVersionAsync(string group, CancellationToken cancellationToken)
    {
        var versionKey = GroupVersionKey(group);

        var version = await cache.GetAsync<string>(versionKey, cancellationToken);
        if (version is not null)
            return version;

        version = NewVersion();
        await cache.SetAsync(versionKey, version, settings: null, cancellationToken);
        return version;
    }

    private static string GroupVersionKey(string group) => $"{GroupVersionPrefix}:{group}";

    private static string NewVersion() => Guid.NewGuid().ToString("N");
}
