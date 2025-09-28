using Microsoft.Extensions.Caching.Distributed;
using RedisCacheDemoApp.Models;
using System.Text.Json;

namespace RedisCacheDemoApp.Services;

public class ProductService : IProductService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<ProductService> _logger;
    private const string PRODUCTS_CACHE_KEY = "products:all";
    private const string PRODUCT_CACHE_PREFIX = "product:id:";
    private const string CATEGORY_CACHE_PREFIX = "products:category:";
    private const string CACHE_KEYS_SET = "cache_keys:products";

    public ProductService(IDistributedCache cache, ILogger<ProductService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<(List<Product> products, CacheInfo cacheInfo)> GetProductsAsync()
    {
        var cacheInfo = new CacheInfo
        {
            Key = PRODUCTS_CACHE_KEY,
            RetrievedAt = DateTime.Now
        };

        // Step 1: Try to get from Redis cache first
        var cachedData = await _cache.GetStringAsync(PRODUCTS_CACHE_KEY);
        if (!string.IsNullOrEmpty(cachedData))
        {
            _logger.LogInformation("Products retrieved from Redis cache");
            var cachedProducts = JsonSerializer.Deserialize<List<Product>>(cachedData);
            cacheInfo.IsFromCache = true;
            cacheInfo.Message = "Data retrieved from Redis cache";
            return (cachedProducts ?? new List<Product>(), cacheInfo);
        }

        // Step 2: If not in cache, simulate database call
        _logger.LogInformation("Products not found in cache, simulating database call");
        await Task.Delay(2000); // Simulate slow database call

        var products = GenerateProducts();

        // Step 3: Store in Redis with expiration
        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10), // Cache for 10 minutes
            SlidingExpiration = TimeSpan.FromMinutes(5) // Extend if accessed within 5 minutes
        };

        var serializedData = JsonSerializer.Serialize(products);
        await _cache.SetStringAsync(PRODUCTS_CACHE_KEY, serializedData, cacheOptions);

        // Track cache key
        await AddToCacheKeysSetAsync(PRODUCTS_CACHE_KEY);

        cacheInfo.IsFromCache = false;
        cacheInfo.Message = "Data retrieved from database and cached in Redis";
        cacheInfo.Expiration = cacheOptions.AbsoluteExpirationRelativeToNow;

        return (products, cacheInfo);
    }

    public async Task<(Product? product, CacheInfo cacheInfo)> GetProductByIdAsync(int id)
    {
        var cacheKey = $"{PRODUCT_CACHE_PREFIX}{id}";
        var cacheInfo = new CacheInfo
        {
            Key = cacheKey,
            RetrievedAt = DateTime.Now
        };

        // Try Redis cache first
        var cachedData = await _cache.GetStringAsync(cacheKey);
        if (!string.IsNullOrEmpty(cachedData))
        {
            _logger.LogInformation($"Product {id} retrieved from Redis cache");
            var cachedProduct = JsonSerializer.Deserialize<Product>(cachedData);
            cacheInfo.IsFromCache = true;
            cacheInfo.Message = "Single product retrieved from Redis cache";
            return (cachedProduct, cacheInfo);
        }

        // Simulate database call
        await Task.Delay(1000);
        var product = GenerateProducts().FirstOrDefault(p => p.Id == id);

        if (product != null)
        {
            // Cache individual product with shorter expiration
            var cacheOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15),
                SlidingExpiration = TimeSpan.FromMinutes(7)
            };

            var serializedData = JsonSerializer.Serialize(product);
            await _cache.SetStringAsync(cacheKey, serializedData, cacheOptions);
            await AddToCacheKeysSetAsync(cacheKey);

            cacheInfo.IsFromCache = false;
            cacheInfo.Message = "Single product retrieved from database and cached in Redis";
            cacheInfo.Expiration = cacheOptions.AbsoluteExpirationRelativeToNow;
        }
        else
        {
            cacheInfo.Message = "Product not found";
        }

        return (product, cacheInfo);
    }

    public async Task<List<Product>> GetProductsByCategoryAsync(string category)
    {
        var cacheKey = $"{CATEGORY_CACHE_PREFIX}{category.ToLower()}";

        var cachedData = await _cache.GetStringAsync(cacheKey);
        if (!string.IsNullOrEmpty(cachedData))
        {
            _logger.LogInformation($"Products for category {category} retrieved from Redis cache");
            return JsonSerializer.Deserialize<List<Product>>(cachedData) ?? new List<Product>();
        }

        // Simulate database call
        await Task.Delay(1500);
        var products = GenerateProducts().Where(p =>
            p.Category.Equals(category, StringComparison.OrdinalIgnoreCase)).ToList();

        // Cache category results
        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(8)
        };

        var serializedData = JsonSerializer.Serialize(products);
        await _cache.SetStringAsync(cacheKey, serializedData, cacheOptions);
        await AddToCacheKeysSetAsync(cacheKey);

        return products;
    }

    public async Task<Product> CreateProductAsync(Product product)
    {
        // Simulate database create
        await Task.Delay(500);
        product.Id = Random.Shared.Next(1000, 9999);
        product.CreatedAt = DateTime.Now;

        // Cache the new product
        var cacheKey = $"{PRODUCT_CACHE_PREFIX}{product.Id}";
        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15)
        };

        var serializedData = JsonSerializer.Serialize(product);
        await _cache.SetStringAsync(cacheKey, serializedData, cacheOptions);
        await AddToCacheKeysSetAsync(cacheKey);

        // Invalidate related caches
        await InvalidateRelatedCachesAsync(product);

        _logger.LogInformation($"Product {product.Id} created and cached");
        return product;
    }

    public async Task<Product> UpdateProductAsync(Product product)
    {
        // Simulate database update
        await Task.Delay(500);

        // Update cache
        var cacheKey = $"{PRODUCT_CACHE_PREFIX}{product.Id}";
        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15)
        };

        var serializedData = JsonSerializer.Serialize(product);
        await _cache.SetStringAsync(cacheKey, serializedData, cacheOptions);

        // Invalidate related caches (all products, category)
        await InvalidateRelatedCachesAsync(product);

        _logger.LogInformation($"Product {product.Id} updated and cache refreshed");
        return product;
    }

    public async Task DeleteProductAsync(int id)
    {
        // Simulate database delete
        await Task.Delay(300);

        // Remove from cache
        var cacheKey = $"{PRODUCT_CACHE_PREFIX}{id}";
        await _cache.RemoveAsync(cacheKey);
        await RemoveFromCacheKeysSetAsync(cacheKey);

        // Invalidate related caches
        await _cache.RemoveAsync(PRODUCTS_CACHE_KEY);
        await RemoveFromCacheKeysSetAsync(PRODUCTS_CACHE_KEY);

        _logger.LogInformation($"Product {id} deleted and removed from cache");
    }

    public async Task ClearProductsCacheAsync()
    {
        // Get all product-related cache keys and remove them
        var keys = await GetCacheKeysAsync();
        foreach (var key in keys)
        {
            await _cache.RemoveAsync(key);
        }

        // Clear the keys tracking set
        await _cache.RemoveAsync(CACHE_KEYS_SET);

        _logger.LogInformation("All products cache cleared");
    }

    public async Task<List<string>> GetCacheKeysAsync()
    {
        // In a real Redis implementation, you might use Redis SCAN command
        // For demo purposes, we'll track keys in a simple way
        var keysData = await _cache.GetStringAsync(CACHE_KEYS_SET);
        if (string.IsNullOrEmpty(keysData))
            return new List<string>();

        return JsonSerializer.Deserialize<List<string>>(keysData) ?? new List<string>();
    }

    private async Task InvalidateRelatedCachesAsync(Product product)
    {
        // Remove all products cache
        await _cache.RemoveAsync(PRODUCTS_CACHE_KEY);
        await RemoveFromCacheKeysSetAsync(PRODUCTS_CACHE_KEY);

        // Remove category cache
        var categoryKey = $"{CATEGORY_CACHE_PREFIX}{product.Category.ToLower()}";
        await _cache.RemoveAsync(categoryKey);
        await RemoveFromCacheKeysSetAsync(categoryKey);
    }

    private async Task AddToCacheKeysSetAsync(string key)
    {
        var keys = await GetCacheKeysAsync();
        if (!keys.Contains(key))
        {
            keys.Add(key);
            var serializedKeys = JsonSerializer.Serialize(keys);
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24)
            };
            await _cache.SetStringAsync(CACHE_KEYS_SET, serializedKeys, options);
        }
    }

    private async Task RemoveFromCacheKeysSetAsync(string key)
    {
        var keys = await GetCacheKeysAsync();
        if (keys.Remove(key))
        {
            var serializedKeys = JsonSerializer.Serialize(keys);
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24)
            };
            await _cache.SetStringAsync(CACHE_KEYS_SET, serializedKeys, options);
        }
    }

    private List<Product> GenerateProducts()
    {
        return new List<Product>
            {
                new() { Id = 1, Name = "Gaming Laptop", Price = 1299.99m, Category = "Electronics",
                        CreatedAt = DateTime.Now.AddDays(-10), Tags = new() { "gaming", "laptop", "high-performance" } },
                new() { Id = 2, Name = "Wireless Mouse", Price = 49.99m, Category = "Electronics",
                        CreatedAt = DateTime.Now.AddDays(-5), Tags = new() { "mouse", "wireless", "ergonomic" } },
                new() { Id = 3, Name = "Mechanical Keyboard", Price = 129.99m, Category = "Electronics",
                        CreatedAt = DateTime.Now.AddDays(-3), Tags = new() { "keyboard", "mechanical", "rgb" } },
                new() { Id = 4, Name = "Programming Book", Price = 39.99m, Category = "Education",
                        CreatedAt = DateTime.Now.AddDays(-7), Tags = new() { "book", "programming", "learning" } },
                new() { Id = 5, Name = "Premium Pen Set", Price = 24.99m, Category = "Stationery",
                        CreatedAt = DateTime.Now.AddDays(-2), Tags = new() { "pen", "writing", "premium" } }
            };
    }
}
