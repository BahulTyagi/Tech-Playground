using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using System.Collections;
using System.Reflection;

namespace InMemoryCacheApp.Controllers;

[Route("api/[controller]")]
[ApiController]
public class CacheController : ControllerBase
{
    private readonly IMemoryCache _cache;

    public CacheController(IMemoryCache cache)
    {
        _cache = cache;
    }

    /// <summary>
    /// Get cache statistics - demonstrates cache introspection
    /// </summary>
    [HttpGet("stats")]
    public ActionResult<object> GetCacheStats()
    {
        // Get cache field using reflection (for demonstration only)
        var field = typeof(MemoryCache).GetField("_coherentState", BindingFlags.NonPublic | BindingFlags.Instance);
        var coherentState = field?.GetValue(_cache);
        var entriesCollection = coherentState?.GetType().GetProperty("EntriesCollection", BindingFlags.NonPublic | BindingFlags.Instance);
        var entries = (IDictionary?)entriesCollection?.GetValue(coherentState);

        return Ok(new
        {
            TotalEntries = entries?.Count ?? 0,
            Timestamp = DateTime.Now,
            Message = "Cache statistics retrieved"
        });
    }

    /// <summary>
    /// Manually add item to cache - demonstrates programmatic cache manipulation
    /// </summary>
    [HttpPost("add")]
    public ActionResult AddToCache([FromBody] CacheRequest request)
    {
        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(request.ExpirationMinutes),
            Priority = CacheItemPriority.Normal
        };

        _cache.Set(request.Key, request.Value, options);

        return Ok(new
        {
            Message = $"Item added to cache with key '{request.Key}'",
            ExpiresAt = DateTime.Now.AddMinutes(request.ExpirationMinutes)
        });
    }

    /// <summary>
    /// Get item from cache by key
    /// </summary>
    [HttpGet("{key}")]
    public ActionResult GetFromCache(string key)
    {
        if (_cache.TryGetValue(key, out var value))
        {
            return Ok(new
            {
                Key = key,
                Value = value,
                IsFound = true,
                RetrievedAt = DateTime.Now
            });
        }

        return NotFound(new
        {
            Key = key,
            IsFound = false,
            Message = "Item not found in cache"
        });
    }

    /// <summary>
    /// Remove item from cache
    /// </summary>
    [HttpDelete("{key}")]
    public ActionResult RemoveFromCache(string key)
    {
        _cache.Remove(key);
        return Ok(new { Message = $"Item with key '{key}' removed from cache" });
    }
}

public class CacheRequest
{
    public string Key { get; set; } = string.Empty;
    public object Value { get; set; } = new();
    public int ExpirationMinutes { get; set; } = 5;
}
