using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace DonationHub.Infrastructure.Persistence.Cache;

public sealed class CacheService(
    IMemoryCache memoryCache,
    IOptions<CacheOptions> cacheOptions) : ICacheService
{
    private const string GroupVersionPrefix = "cache-group-version";
    private const long EntrySize = 1;

    public async Task<T?> GetOrCreateAsync<T>(
        string cacheKey,
        Func<CancellationToken, Task<T?>> factory,
        CacheEntrySettings? settings = null,
        string? group = null,
        CancellationToken cancellationToken = default)
    {
        var key = BuildKey(cacheKey, group);

        if (memoryCache.TryGetValue(key, out T? cachedValue))
            return cachedValue;

        var value = await factory(cancellationToken);

        if (value is null)
            return value;

        memoryCache.Set(key, value, BuildEntryOptions(settings ?? cacheOptions.Value.ToSettings()));

        return value;
    }

    public Task RemoveAsync(string cacheKey, CancellationToken cancellationToken = default)
    {
        memoryCache.Remove(cacheKey);
        return Task.CompletedTask;
    }

    public Task InvalidateGroupAsync(string group, CancellationToken cancellationToken = default)
    {
        memoryCache.Set(GroupVersionKey(group), NewVersion(), GroupVersionEntryOptions());
        return Task.CompletedTask;
    }

    private string BuildKey(string cacheKey, string? group)
    {
        if (string.IsNullOrWhiteSpace(group))
            return cacheKey;

        return $"{group}:v={GetGroupVersion(group)}:{cacheKey}";
    }

    private string GetGroupVersion(string group) =>
        memoryCache.GetOrCreate(GroupVersionKey(group), entry =>
        {
            entry.SetOptions(GroupVersionEntryOptions());
            return NewVersion();
        })!;

    private static string GroupVersionKey(string group) => $"{GroupVersionPrefix}:{group}";

    private static string NewVersion() => Guid.NewGuid().ToString("N");

    private static MemoryCacheEntryOptions GroupVersionEntryOptions() => new()
    {
        Priority = CacheItemPriority.NeverRemove,
        Size = EntrySize
    };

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
