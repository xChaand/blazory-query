using System.Collections.Concurrent;
using System.Net.Http.Json;

namespace BlazoryQuery.Lib;
/// <summary>
/// Cached api wrapper for GET requests with stale time and auto-eviction support.
/// Provides data, loading state, and error handling.
/// 
/// Default cache time = 120s
/// 
/// </summary>
/// <typeparam name="TData">The type of data returned by the query</typeparam>
public class QueryResult<TData> where TData : class
{
    private readonly string _url;
    private readonly HttpClient _httpClient;
    private readonly string? _cacheKey;
    private readonly TimeSpan _staleTime;

    public TData? Data { get; private set; }
    public Exception? Error { get; private set; }
    public bool IsError => Error != null;
    public bool IsSuccess => Data != null && !IsError;
    public DateTime? LastFetched { get; private set; }
    public bool isHit = false;

    // callers will use this to subscribe within the component. 
    public event Action<bool>? PendingChanged;

    private bool _isPending;
    public bool IsPending
    {
        get => _isPending;
        private set
        {
            if (_isPending != value)
            {
                _isPending = value;
                PendingChanged?.Invoke(_isPending);
            }
        }
    }

    private static readonly ConcurrentDictionary<string, object> _cache = new();

    private QueryResult(string url, HttpClient httpClient, string? cacheKey = null, TimeSpan? staleTime = null)
    {
        _url = url ?? throw new ArgumentNullException(nameof(url));
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _cacheKey = cacheKey;
        _staleTime = staleTime ?? TimeSpan.FromMinutes(2); // Default is 2m
    }

    /// <summary>
    /// Fetches data from the API endpoint.
    /// </summary>
    /// <returns>The current QueryState instance for chaining</returns>
    public async Task<QueryResult<TData>> GetAsync()
    {
        if (IsPending)
        {
            return this;
        }

        // Check cache first if we have a cache key and aren't forcing refresh
        if (_cacheKey != null && TryGetFromCache(_cacheKey, out var cachedData))
        {

            Data = cachedData;
            LastFetched = DateTime.UtcNow;
            isHit = true;
            return this;
        }

        try
        {
            IsPending = true;
            Error = null;

            var fetchedData = await _httpClient.GetFromJsonAsync<TData>(_url);

            if (fetchedData == null)
            {
                throw new InvalidOperationException("Received null data from API");
            }

            Data = fetchedData;
            LastFetched = DateTime.UtcNow;

            // Store in cache if we have a cache key
            if (_cacheKey != null)
            {
                StoreInCache(_cacheKey, fetchedData);
            }
        }
        catch (Exception ex)
        {
            Error = ex;
            // Once frontend analytics (APEX-8133) is captured, log accordingly.
        }
        finally
        {
            IsPending = false;
        }

        return this;
    }
    private bool TryGetFromCache(string cacheKey, out TData? data)
    {
        var cacheManager = QueryCacheManager.Instance;
        if (cacheManager.TryGetEntry<TData>(cacheKey, out var entry) && entry != null)
        {
            if (DateTime.UtcNow - entry.Timestamp <= _staleTime)
            {
                data = entry.Data;
                return true;
            }
            // Data is stale, remove from cache
            _ = cacheManager.RemoveEntry(cacheKey);
        }
        data = null;
        return false;
    }


    private void StoreInCache(string cacheKey, TData data)
    {
        QueryCacheManager.Instance.SetEntry(cacheKey, data);
    }

    public static void InvalidateCache(string cacheKey)
    {
        var cacheManager = QueryCacheManager.Instance;
        // Re-enable for debugging if needed
        // Console.WriteLine($"Cache length before removal: {cacheManager.Cache.Count}");
        // Console.WriteLine($"Cache contains key '{cacheKey}': {cacheManager.Cache.ContainsKey(cacheKey)}");

        _ = cacheManager.RemoveEntry(cacheKey);

        // Console.WriteLine($"Cache for '{cacheKey}' was invalidated: {result}");
        // Console.WriteLine($"Cache length after removal: {cacheManager.Cache.Count}");
    }


    public static void InvalidateAllCache()
    {
        QueryCacheManager.Instance.Clear();
    }

    /// <summary>
    /// Creates a builder for configuring a QueryState instance.
    /// </summary>
    public class Builder
    {
        private string _url = string.Empty;
        private HttpClient? _httpClient;
        private string? _cacheKey;
        private TimeSpan? _staleTime;

        public Builder()
        {
        }

        /// <summary>
        /// Sets the URL for the API endpoint.
        /// </summary>
        public Builder WithUrl(string url)
        {
            _url = url;
            return this;
        }

        /// <summary>
        /// Sets the HttpClient to use for requests.
        /// </summary>
        public Builder WithHttpClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
            return this;
        }

        /// <summary>
        /// Sets the cache key for this query.
        /// </summary>
        public Builder WithCacheKey(string cacheKey)
        {
            _cacheKey = cacheKey;
            return this;
        }

        /// <summary>
        /// Sets the stale time for cached data.
        /// </summary>
        public Builder WithStaleTime(int timeSecs)
        {
            _staleTime = TimeSpan.FromSeconds(timeSecs);
            return this;
        }

        public QueryResult<TData> Build()
        {
            if (string.IsNullOrEmpty(_url))
            {
                throw new InvalidOperationException("URL must be specified");
            }

            if (_httpClient == null)
            {
                throw new InvalidOperationException("HttpClient must be specified");
            }

            return new QueryResult<TData>(_url, _httpClient, _cacheKey, _staleTime);
        }

        public async Task<QueryResult<TData>> GetAsync()
        {
            var instance = Build();
            return await instance.GetAsync();
        }
    }

    /// <summary>
    /// Creates a new QueryState builder for the specified data type.
    /// </summary>
    public static Builder Create()
    {
        return new Builder();
    }

    /// <summary>
    /// Quick static method to create a QueryState and immediately fetch data.
    /// </summary>
    public static async Task<QueryResult<TData>> GetAsync(string url, HttpClient httpClient, string? cacheKey = null)
    {
        var query = new QueryResult<TData>(url, httpClient, cacheKey);
        await query.GetAsync();
        return query;
    }
}
