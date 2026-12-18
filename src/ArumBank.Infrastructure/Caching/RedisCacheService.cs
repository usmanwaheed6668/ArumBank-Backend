using System.Text.Json;
using ArumBank.Application.Options;
using ArumBank.Domain.Interfaces;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace ArumBank.Infrastructure.Caching;

public sealed class RedisCacheService(IConnectionMultiplexer mux, IOptions<RedisSettings> options) : ICacheService
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private readonly IDatabase _db = mux.GetDatabase();
    private readonly string _prefix = options.Value.InstanceName;

    private string Key(string key) => string.Concat(_prefix, key);

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        var raw = await _db.StringGetAsync(Key(key));
        return raw.IsNullOrEmpty ? default : JsonSerializer.Deserialize<T>(raw.ToString(), JsonOpts);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(value, JsonOpts);
        await _db.StringSetAsync(Key(key), json, ttl);
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default) =>
        await _db.KeyDeleteAsync(Key(key));

    public async Task<T> GetOrSetAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan ttl, CancellationToken ct = default)
    {
        var cached = await GetAsync<T>(key, ct);
        if (cached is not null) return cached;

        var fresh = await factory(ct);
        if (fresh is not null) await SetAsync(key, fresh, ttl, ct);
        return fresh;
    }

    public async Task<string?> GetStringAsync(string key, CancellationToken ct = default)
    {
        var val = await _db.StringGetAsync(Key(key));
        return val.IsNullOrEmpty ? null : val.ToString();
    }

    public Task SetStringAsync(string key, string value, TimeSpan ttl, CancellationToken ct = default) =>
        _db.StringSetAsync(Key(key), value, ttl);

    public async Task<long> IncrementWithTtlAsync(string key, TimeSpan ttl, CancellationToken ct = default)
    {
        var fullKey = Key(key);
        var count = await _db.StringIncrementAsync(fullKey);
        if (count == 1) await _db.KeyExpireAsync(fullKey, ttl);
        return count;
    }
}
