using System.Net.Http.Json;

namespace BlazoryQuery.Lib;

/// <summary>
/// A api wrapper for mutations with key based cache auto-invalidate support.
/// Returns Data, IsPending, IsError and Error 
/// 
/// Sample usage: 
/// 
///  createWorkFlowMutation = MutationResult<CreateWorkflowDto, CreateWorkflowDto>.Create()
///      .WithUrl("api/v1/workflows")
///      .WithHttpClient(Http)
///      .WithPayload(workflow)
///      .WithInvalidateOnSuccess("workflows")
///      .Build();
/// 
/// //  Subscribe to pending changes to trigger UI updates
///  createWorkFlowMutation.PendingChanged += (_) => InvokeAsync(StateHasChanged);
///
///  Execute the mutation
///  createWorkFlowMutation = await createWorkFlowMutation.PostAsync();
///  
/// </summary>
/// <typeparam name="TData">The type of data returned by the mutation</typeparam>
/// <typeparam name="TVariables">The type of data sent to the mutation</typeparam>
public class MutationResult<TData, TVariables> where TData : class where TVariables : class
{
    private readonly string _url;
    private readonly HttpClient _httpClient;
    private readonly string[] _invalidateOnSuccessKeys;
    private TVariables _variables;

    public TData? Data { get; private set; }
    public Exception? Error { get; private set; }
    public bool IsError => Error != null;
    public bool IsSuccess => Data != null && !IsError;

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

    private MutationResult(string url, HttpClient httpClient, TVariables variables, string[]? invalidateOnSuccessKeys = null)
    {
        _url = url ?? throw new ArgumentNullException(nameof(url));
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _invalidateOnSuccessKeys = invalidateOnSuccessKeys ?? Array.Empty<string>();
        _variables = variables;
    }

    /// <summary>
    /// Executes the mutation for POST with the provided variables.
    /// </summary>
    /// <returns>The current MutationState instance for chaining</returns>
    public async Task<MutationResult<TData, TVariables>> PostAsync()
    {
        if (IsPending)
        {
            return this;
        }

        try
        {
            IsPending = true;
            Error = null;
            Data = null;

            // Remove the artificial delay that was in the original code
            // await Task.Delay(2000); 

            var response = await _httpClient.PostAsJsonAsync(_url, _variables);

            _ = response.EnsureSuccessStatusCode();

            Data = await response.Content.ReadFromJsonAsync<TData>();

            // Invalidate related caches on success
            if (IsSuccess)
            {
                foreach (var cacheKey in _invalidateOnSuccessKeys)
                {
                    QueryResult<TData>.InvalidateCache(cacheKey);
                }
            }
        }
        catch (Exception ex)
        {
            Error = ex;
            // Optionally log the error here 
        }
        finally
        {
            IsPending = false;
        }

        return this;
    }

    /// <summary>
    /// Executes the mutation for PUT with the provided variables.
    /// </summary>
    /// <returns>The current MutationState instance for chaining</returns>
    public async Task<MutationResult<TData, TVariables>> PutAsync()
    {
        if (IsPending)
        {
            return this;
        }

        try
        {
            IsPending = true;
            Error = null;
            Data = null;

            var response = await _httpClient.PutAsJsonAsync(_url, _variables);

            _ = response.EnsureSuccessStatusCode();

            Data = await response.Content.ReadFromJsonAsync<TData>();

            // Invalidate related caches on success
            if (IsSuccess)
            {
                foreach (var cacheKey in _invalidateOnSuccessKeys)
                {
                    QueryResult<TData>.InvalidateCache(cacheKey);
                }
            }
        }
        catch (Exception ex)
        {
            Error = ex;
        }
        finally
        {
            IsPending = false;
        }

        return this;
    }

    /// <summary>
    /// Executes the mutation for DELETE with the provided variables.
    /// </summary>
    /// <returns>The current MutationState instance for chaining</returns>
    public async Task<MutationResult<TData, TVariables>> DeleteAsync()
    {
        if (IsPending)
        {
            return this;
        }

        try
        {
            IsPending = true;
            Error = null;
            Data = null;

            var response = await _httpClient.DeleteAsync(_url);
            _ = response.EnsureSuccessStatusCode();

            // Invalidate related caches on success
            foreach (var cacheKey in _invalidateOnSuccessKeys)
            {
                // Console.WriteLine("Invalidating cache for key after delete: " + cacheKey);
                QueryResult<TData>.InvalidateCache(cacheKey);
            }

        }
        catch (Exception ex)
        {
            Error = ex;
            // Optionally log the error here 
        }
        finally
        {
            IsPending = false;
        }

        return this;
    }

    /// <summary>
    /// Creates a builder for configuring a MutationState instance.
    /// </summary>
    public class Builder
    {
        private string _url = string.Empty;
        private HttpClient? _httpClient;
        private string[]? _invalidateOnSuccessKeys;
        private TVariables? _variables;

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

        public Builder WithPayload(TVariables variables)
        {
            _variables = variables;
            return this;
        }

        /// <summary>
        /// Sets the cache keys to invalidate on successful mutation.
        /// </summary>
        public Builder WithInvalidateOnSuccess(params string[] cacheKeys)
        {
            _invalidateOnSuccessKeys = cacheKeys;
            return this;
        }

        /// <summary>
        /// Builds and returns a new MutationState instance.
        /// </summary>
        public MutationResult<TData, TVariables> Build()
        {
            if (string.IsNullOrEmpty(_url))
            {
                throw new InvalidOperationException("URL must be specified");
            }

            if (_httpClient == null)
            {
                throw new InvalidOperationException("HttpClient must be specified");
            }

            if (_variables == null)
            {
                throw new InvalidOperationException("Payload must be specified");
            }

            return new MutationResult<TData, TVariables>(_url, _httpClient, _variables, _invalidateOnSuccessKeys);
        }
    }

    /// <summary>
    /// Creates a new MutationState builder.
    /// </summary>
    public static Builder Create()
    {
        return new Builder();
    }
}
