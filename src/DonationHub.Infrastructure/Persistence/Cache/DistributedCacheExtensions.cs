using DonationHub.Application.Abstractions.Persistence;
using Microsoft.Extensions.Caching.Distributed;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DonationHub.Infrastructure.Persistence.Cache;

public static class DistributedCacheExtensions
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = null,
        WriteIndented = false,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new MoneyJsonConverter() }
    };

    public static Task SetAsync<T>(
        this IDistributedCache cache,
        string key,
        T value,
        DistributedCacheEntryOptions options,
        CancellationToken cancellationToken = default)
    {
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value, SerializerOptions));
        return cache.SetAsync(key, bytes, options, cancellationToken);
    }

    public static Task SetAsync<T>(
        this IDistributedCache cache,
        string key,
        T value,
        CacheEntrySettings? settings,
        CancellationToken cancellationToken = default)
    {
        var options = settings is null ? new DistributedCacheEntryOptions() : BuildEntryOptions(settings);
        return SetAsync(cache, key, value, options, cancellationToken);
    }
    public static async Task<T?> GetAsync<T>(
        this IDistributedCache cache,
        string key,
        CancellationToken cancellationToken = default)
    {
        var bytes = await cache.GetAsync(key, cancellationToken);
        return bytes is null ? default : JsonSerializer.Deserialize<T>(bytes, SerializerOptions);
    }


    public static async Task<T?> GetOrSetAsync<T>(
        this IDistributedCache cache,
        string key,
        Func<CancellationToken, Task<T>> factory,
        CacheEntrySettings settings,
        CancellationToken cancellationToken = default)
    {
        T? value = await cache.GetAsync<T>(key, cancellationToken);

        if (value is not null)
            return value;

        value = await factory(cancellationToken);

        if (value is not null)
        {

            var options = BuildEntryOptions(settings);

            await cache.SetAsync(key, value, options, cancellationToken);
        }

        return value;
    }

    private static DistributedCacheEntryOptions BuildEntryOptions(CacheEntrySettings settings)
    {
        var options = new DistributedCacheEntryOptions()
        {
            AbsoluteExpirationRelativeToNow = settings.AbsoluteExpiration
        };

        if (settings.SlidingExpiration is { } sliding && sliding > TimeSpan.Zero)
            options.SlidingExpiration = sliding;

        return options;
    }

    
}
