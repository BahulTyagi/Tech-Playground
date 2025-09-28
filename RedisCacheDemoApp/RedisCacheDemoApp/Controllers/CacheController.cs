using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace RedisCacheDemoApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CacheController : ControllerBase
    {
        private readonly IDistributedCache _cache;

        public CacheController(IDistributedCache cache)
        {
            _cache = cache;
        }

        /// <summary>
        /// Manually add item to Redis cache - demonstrates programmatic cache manipulation
        /// </summary>
        [HttpPost("add")]
        public async Task<ActionResult> AddToCache([FromBody] CacheRequest request)
        {
            var options = new DistributedCacheEntryOptions();

            if (request.AbsoluteExpirationMinutes > 0)
            {
                options.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(request.AbsoluteExpirationMinutes);
            }

            if (request.SlidingExpirationMinutes > 0)
            {
                options.SlidingExpiration = TimeSpan.FromMinutes(request.SlidingExpirationMinutes);
            }

            var serializedValue = JsonSerializer.Serialize(request.Value);
            await _cache.SetStringAsync(request.Key, serializedValue, options);

            return Ok(new
            {
                Message = $"Item added to Redis cache with key '{request.Key}'",
                Key = request.Key,
                Value = request.Value,
                AbsoluteExpiration = request.AbsoluteExpirationMinutes > 0
                    ? (DateTime?)DateTime.Now.AddMinutes(request.AbsoluteExpirationMinutes) : null,
                SlidingExpiration = request.SlidingExpirationMinutes > 0
                    ? $"{request.SlidingExpirationMinutes} minutes"
                    : null
            });
        }

        /// <summary>
        /// Get item from Redis cache by key
        /// </summary>
        [HttpGet("{key}")]
        public async Task<ActionResult> GetFromCache(string key)
        {
            var cachedValue = await _cache.GetStringAsync(key);

            if (cachedValue != null)
            {
                object? deserializedValue = null;
                try
                {
                    deserializedValue = JsonSerializer.Deserialize<object>(cachedValue);
                }
                catch
                {
                    deserializedValue = cachedValue; // Return as string if deserialization fails
                }

                return Ok(new
                {
                    Key = key,
                    Value = deserializedValue,
                    RawValue = cachedValue,
                    IsFound = true,
                    RetrievedAt = DateTime.Now
                });
            }

            return NotFound(new
            {
                Key = key,
                IsFound = false,
                Message = "Item not found in Redis cache"
            });
        }

        /// <summary>
        /// Remove item from Redis cache
        /// </summary>
        [HttpDelete("{key}")]
        public async Task<ActionResult> RemoveFromCache(string key)
        {
            await _cache.RemoveAsync(key);
            return Ok(new { Message = $"Item with key '{key}' removed from Redis cache" });
        }

        /// <summary>
        /// Test Redis connection
        /// </summary>
        [HttpGet("health")]
        public async Task<ActionResult> TestRedisConnection()
        {
            try
            {
                var testKey = $"health_check_{DateTime.Now.Ticks}";
                var testValue = "Redis is working!";

                // Test write
                await _cache.SetStringAsync(testKey, testValue, new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(10)
                });

                // Test read
                var retrievedValue = await _cache.GetStringAsync(testKey);

                // Cleanup
                await _cache.RemoveAsync(testKey);

                return Ok(new
                {
                    Status = "Healthy",
                    Message = "Redis connection is working properly",
                    TestWrite = "Success",
                    TestRead = retrievedValue == testValue ? "Success" : "Failed",
                    Timestamp = DateTime.Now
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Status = "Unhealthy",
                    Message = "Redis connection failed",
                    Error = ex.Message,
                    Timestamp = DateTime.Now
                });
            }
        }
    }

    public class CacheRequest
    {
        public string Key { get; set; } = string.Empty;
        public object Value { get; set; } = new();
        public int AbsoluteExpirationMinutes { get; set; } = 0;
        public int SlidingExpirationMinutes { get; set; } = 0;
    }
}