# Blazory Query

A client-side caching library that uses key-based cache management with automatic invalidation support for API queries and mutations.

## Building and Running

### Configure NuGet

First thing you must do is configure your nuget to be able to access the dependencies of this solution.

See [Creating a personal access token](https://docs.github.com/en/authentication/keeping-your-account-and-data-secure/creating-a-personal-access-token). This token must have at least the “read:packages” scope.

### Build and Run

```bash
# Build the library
dotnet build .\BlazoryQuery.Lib\

# Run tests
dotnet test

# Run App
dotnet run --project .\BlazoryQuery.App\
```
## Usage

### Setup
Add the latest Blazory Query package to your Blazor project:
```bash
dotnet add package BlazoryQuery
```
### Query Example

```csharp
// Create a query with caching
var query = QueryResult<TodoItem>.Create()
    .WithUrl("/api/todos")
    .WithHttpClient(httpClient)
    .WithCacheKey("todos")
    .WithStaleTime(120) // 120 seconds
    .Build();

// Execute the query
await query.GetAsync();

// Access the results
if (query.IsSuccess)
{
    var todos = query.Data;
}
```

### Mutation Example

```csharp
// Create a mutation that invalidates cache
var mutation = MutationResult<TodoItem, CreateTodoDto>.Create()
    .WithUrl("/api/todos")
    .WithHttpClient(httpClient)
    .WithPayload(newTodo)
    .WithInvalidateOnSuccess("todos")
    .Build();

// Execute the mutation
await mutation.PostAsync();

// Check the result
if (mutation.IsSuccess)
{
    var createdTodo = mutation.Data;
}
```

### Cache Management

```csharp
// Invalidate specific cache
QueryResult<TodoItem>.InvalidateCache("todos");

// Clear all cache
QueryResult<TodoItem>.InvalidateAllCache();

// Direct cache manager access
var cacheManager = QueryCacheManager.Instance;
cacheManager.Clear();
```


<hr>

## Maintenance (only for admin contributers)

### Publishing

To publish a new version of Blazory Query, follow these steps:
1. create a tag for the new version:

   ```bash
   git tag vX.Y.Z # Tag must start with 'v' otherwise it will be ignored by the pipeline
   git push origin vX.Y.Z
   ```
2. The CI pipeline will automatically build and publish the NuGet to GitHub Packages.
