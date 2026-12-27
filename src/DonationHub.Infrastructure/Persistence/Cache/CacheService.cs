using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Options;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DonationHub.Infrastructure.Persistence.Cache;

public sealed class CacheService(
    IDistributedCache cache,
    IOptions<CacheOptions> cacheOptions,
    ILogger<CacheService> logger) : ICacheService
{
    private const string GroupVersionPrefix = "cache-group-version";

    public async Task<T?> GetOrCreateAsync<T>(
        string cacheKey,
        Func<CancellationToken, Task<T?>> factory,
        CacheEntrySettings? settings = null,
        string? group = null,
        CancellationToken cancellationToken = default)
    {
        string key;

        try
        {
            key = await BuildKeyAsync(cacheKey, group, cancellationToken);

            var cached = await cache.GetAsync<T>(key, cancellationToken);
            if (cached is not null)
                return cached;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Cache read failed for {CacheKey}. Falling back to the database.", cacheKey);
            return await factory(cancellationToken);
        }

        var value = await factory(cancellationToken);

        if (value is null)
            return value;

        try
        {
            await cache.SetAsync(key, value, settings ?? cacheOptions.Value.ToSettings(), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Cache write failed for {CacheKey}.", cacheKey);
        }

        return value;
    }

    public async Task RemoveAsync(string cacheKey, CancellationToken cancellationToken = default)
    {
        try
        {
            await cache.RemoveAsync(cacheKey, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Cache remove failed for {CacheKey}. The entry will expire on its own.", cacheKey);
        }
    }

    public async Task InvalidateGroupAsync(string group, CancellationToken cancellationToken = default)
    {
        try
        {
            await cache.SetAsync(GroupVersionKey(group), NewVersion(), settings: null, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Cache group invalidation failed for {CacheGroup}. Its entries will expire on their own.", group);
        }
    }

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
