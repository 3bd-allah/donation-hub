using DonationHub.Application.Abstractions.Persistence;
using Microsoft.Extensions.Caching.Memory;

namespace DonationHub.Infrastructure.Persistence.Cache;

public static class MemoryCacheExtensions
{
    private const long EntrySize = 1;

    public static Task<T?> GetAsync<T>(
        this IMemoryCache cache,
        string key,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(cache.TryGetValue(key, out T? value) ? value : default);
    }

    public static Task SetAsync<T>(
        this IMemoryCache cache,
        string key,
        T value,
        CacheEntrySettings? settings,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var options = settings is null
            ? new MemoryCacheEntryOptions { Priority = CacheItemPriority.NeverRemove, Size = EntrySize }
            : BuildEntryOptions(settings);

        cache.Set(key, value, options);
        return Task.CompletedTask;
    }

    public static Task SetAsync<T>(
        this IMemoryCache cache,
        string key,
        T value,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        cache.Set(key, value, new MemoryCacheEntryOptions
        {
            Priority = CacheItemPriority.NeverRemove,
            Size = EntrySize
        });
        return Task.CompletedTask;
    }

    public static async Task<T?> GetOrSetAsync<T>(
        this IMemoryCache cache,
        string key,
        Func<CancellationToken, Task<T>> factory,
        CacheEntrySettings settings,
        CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(key, out T? value) && value is not null)
            return value;

        value = await factory(cancellationToken);

        if (value is not null)
            await cache.SetAsync(key, value, settings, cancellationToken);

        return value;
    }

    public static Task RemoveAsync(
        this IMemoryCache cache,
        string key,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        cache.Remove(key);
        return Task.CompletedTask;
    }

    private static MemoryCacheEntryOptions BuildEntryOptions(CacheEntrySettings settings)
    {
        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = settings.AbsoluteExpiration,
            Size = EntrySize
        };

        if (settings.SlidingExpiration is { } sliding && sliding > TimeSpan.Zero)
            options.SlidingExpiration = sliding;

        return options;
    }
}
