using BlazoryQuery.Lib;
using Xunit;

namespace BlazoryQuery.Tests;

public class CacheManagerTests
{
    [Fact]
    public void Instance_ShouldReturnSameInstance()
    {
        // Arrange & Act
        var instance1 = QueryCacheManager.Instance;
        var instance2 = QueryCacheManager.Instance;

        // Assert
        Assert.Same(instance1, instance2);
    }

    [Fact]
    public void SetEntry_ShouldStoreData()
    {
        // Arrange
        var cacheManager = QueryCacheManager.Instance;
        var key = "test-key";
        var data = new TestData { Id = 1, Name = "Test" };

        // Act
        cacheManager.SetEntry(key, data);
        var result = cacheManager.TryGetEntry<TestData>(key, out var entry);

        // Assert
        Assert.True(result);
        Assert.NotNull(entry);
        Assert.Equal(data.Id, entry!.Data.Id);
        Assert.Equal(data.Name, entry.Data.Name);
    }

    [Fact]
    public void TryGetEntry_WithNonExistentKey_ShouldReturnFalse()
    {
        // Arrange
        var cacheManager = QueryCacheManager.Instance;
        cacheManager.Clear(); // Clear any existing cache

        // Act
        var result = cacheManager.TryGetEntry<TestData>("non-existent", out var entry);

        // Assert
        Assert.False(result);
        Assert.Null(entry);
    }

    [Fact]
    public void RemoveEntry_ShouldRemoveFromCache()
    {
        // Arrange
        var cacheManager = QueryCacheManager.Instance;
        var key = "remove-test";
        var data = new TestData { Id = 2, Name = "Remove Test" };
        cacheManager.SetEntry(key, data);

        // Act
        var removed = cacheManager.RemoveEntry(key);
        var exists = cacheManager.TryGetEntry<TestData>(key, out _);

        // Assert
        Assert.True(removed);
        Assert.False(exists);
    }

    [Fact]
    public void Clear_ShouldRemoveAllEntries()
    {
        // Arrange
        var cacheManager = QueryCacheManager.Instance;
        cacheManager.SetEntry("key1", new TestData { Id = 1, Name = "Test1" });
        cacheManager.SetEntry("key2", new TestData { Id = 2, Name = "Test2" });

        // Act
        cacheManager.Clear();

        // Assert
        Assert.False(cacheManager.TryGetEntry<TestData>("key1", out _));
        Assert.False(cacheManager.TryGetEntry<TestData>("key2", out _));
        Assert.Empty(cacheManager.Cache);
    }

    [Fact]
    public void CacheEntry_ShouldStoreTimestamp()
    {
        // Arrange
        var data = new TestData { Id = 3, Name = "Timestamp Test" };
        var beforeTime = DateTime.UtcNow;

        // Act
        var entry = new QueryCacheManager.CacheEntry<TestData>(data);
        var afterTime = DateTime.UtcNow;

        // Assert
        Assert.Equal(data, entry.Data);
        Assert.InRange(entry.Timestamp, beforeTime.AddSeconds(-1), afterTime.AddSeconds(1));
    }

    private class TestData
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
