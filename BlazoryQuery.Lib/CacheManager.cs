using System.Collections.Concurrent;

namespace BlazoryQuery.Lib;

/// <summary>
/// Singleton cache class used by CachedQueryResult and CachedMutationResult.
/// </summary>
public sealed class QueryCacheManager
{
    private static readonly Lazy<QueryCacheManager> _instance = new(() => new QueryCacheManager());
    public static QueryCacheManager Instance => _instance.Value;

    private readonly ConcurrentDictionary<string, object> _cache = new();

    private QueryCacheManager() { }

    public class CacheEntry<T> where T : class
    {
        public T Data { get; }
        public DateTime Timestamp { get; }

        public CacheEntry(T data)
        {
            Data = data;
            Timestamp = DateTime.UtcNow;
        }
    }

    public bool TryGetEntry<T>(string key, out CacheEntry<T>? entry) where T : class
    {
        if (_cache.TryGetValue(key, out var obj) && obj is CacheEntry<T> typedEntry)
        {
            entry = typedEntry;
            return true;
        }
        entry = null;
        return false;
    }

    public void SetEntry<T>(string key, T data) where T : class
    {
        _cache[key] = new CacheEntry<T>(data);
    }

    public bool RemoveEntry(string key) => _cache.TryRemove(key, out _);

    public void Clear() => _cache.Clear();

    // for thread safety
    public ConcurrentDictionary<string, object> Cache => _cache;
}
