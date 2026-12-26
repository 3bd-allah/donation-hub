using DonationHub.Application.Abstractions.Persistence;

namespace DonationHub.Application.Shared.Caching;

public sealed class CacheEvictions(ICacheService cache) : ICacheEvictions
{
    private readonly HashSet<string> _keys = [];
    private readonly HashSet<string> _groups = [];

    public void Key(string key) => _keys.Add(key);

    public void Group(string group) => _groups.Add(group);

    public async Task RunAsync()
    {
        foreach (var key in _keys)
            await cache.RemoveAsync(key);

        foreach (var group in _groups)
            await cache.InvalidateGroupAsync(group);

        _keys.Clear();
        _groups.Clear();
    }
}
