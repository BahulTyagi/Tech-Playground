using InMemoryCacheApp.Models;
using Microsoft.Extensions.Caching.Memory;

namespace InMemoryCacheApp.Services
{
    public class ProductService : IProductService
    {

        private readonly IMemoryCache _cache;
        private readonly ILogger<ProductService> _logger;
        private const string PRODUCTS_CACHE_KEY = "all_products";
        private const string PRODUCT_CACHE_PREFIX = "product_";
        private static readonly List<string> _cacheKeys = new();

        public ProductService(ILogger<ProductService> logger, IMemoryCache cache)
        {
            _logger = logger;
            _cache = cache;
        }

        public async void ClearProductCache(int id)
        {
            var cacheKey = $"{PRODUCT_CACHE_PREFIX}{id}";
            _cache.Remove(cacheKey);
            _cacheKeys.Remove(cacheKey);
            _logger.LogInformation($"Product {id} cache cleared");

        }

        public async void ClearProductsCache()
        {
            _cache.Remove(PRODUCTS_CACHE_KEY);
            _cacheKeys.Remove(PRODUCTS_CACHE_KEY);
            _logger.LogInformation("Products cache cleared");
        }

        public List<string> GetCacheKeys()
        {
            return _cacheKeys.ToList();
        }

        public async Task<(Product product, CacheInfo cacheinfo)> GetProductByIdAsync(int id)
        {
            var cacheKey = $"{PRODUCT_CACHE_PREFIX}{id}";
            var cacheInfo = new CacheInfo
            {
                Key = cacheKey,
                RetrievedAt = DateTime.Now
            };


            // Try cache first
            if (_cache.TryGetValue(cacheKey, out Product? cachedProduct) && cachedProduct != null)
            {
                _logger.LogInformation($"Product {id} retrieved from cache");
                cacheInfo.IsFromCache = true;
                cacheInfo.Message = "Single product retrieved from cache";
                return (cachedProduct, cacheInfo);
            }

            // Simulate database call
            await Task.Delay(1000);
            var product = GenerateProducts().FirstOrDefault(p => p.Id == id);

            if (product != null)
            {
                // Cache individual product with shorter expiration
                var cacheOptions = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(3),
                    Priority = CacheItemPriority.High
                };

                _cache.Set(cacheKey, product, cacheOptions);
                _cacheKeys.Add(cacheKey);

                cacheInfo.IsFromCache = false;
                cacheInfo.Message = "Single product retrieved from database and cached";
            }
            else
            {
                cacheInfo.Message = "Product not found";
            }

            return (product, cacheInfo);


        }

        public async Task<(List<Product>, CacheInfo cacheinfo)> GetProductsAsync()
        {
            var cacheInfo = new CacheInfo
            {
                Key=PRODUCTS_CACHE_KEY,
                RetrievedAt= DateTime.Now,
            };


            if (_cache.TryGetValue(PRODUCTS_CACHE_KEY, out List<Product>? cachedProducts) && cachedProducts != null)
            {
                _logger.LogInformation("Products retrieved from cache");
                cacheInfo.IsFromCache = true;
                cacheInfo.Message = "Data retrieved from memory cache";
                return (cachedProducts, cacheInfo);
            }

            // Step 2: If not in cache, simulate database call
            _logger.LogInformation("Products not found in cache, simulating database call");
            await Task.Delay(2000); // Simulate slow database call

            var products = GenerateProducts();

            // Step 3: Store in cache with expiration
            var cacheOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5), // Cache for 5 minutes
                SlidingExpiration = TimeSpan.FromMinutes(2), // Extend cache if accessed within 2 minutes
                Priority = CacheItemPriority.Normal,
                Size = 1 // Optional: for size-based eviction
            };

            // Step 4: Add callback when cache expires
            cacheOptions.PostEvictionCallbacks.Add(new PostEvictionCallbackRegistration
            {
                EvictionCallback = (key, value, reason, state) =>
                {
                    _logger.LogInformation($"Cache entry {key} was evicted. Reason: {reason}");
                    _cacheKeys.Remove(key.ToString() ?? "");
                }
            });

            _cache.Set(PRODUCTS_CACHE_KEY, products, cacheOptions);
            _cacheKeys.Add(PRODUCTS_CACHE_KEY);

            cacheInfo.IsFromCache = false;
            cacheInfo.Message = "Data retrieved from database and cached";

            return (products, cacheInfo);
        }

        public async Task<List<Product>> GetProductsByCategoryAsync(string category)
        {
            var cacheKey = $"products_category_{category.ToLower()}";

            if (_cache.TryGetValue(cacheKey, out List<Product>? cachedProducts) && cachedProducts != null)
            {
                _logger.LogInformation($"Products for category {category} retrieved from cache");
                return cachedProducts;
            }

            // Simulate database call
            await Task.Delay(1500);
            var products = GenerateProducts().Where(p =>
                p.Category.Equals(category, StringComparison.OrdinalIgnoreCase)).ToList();

            // Cache with dependency on main products cache
            var cacheOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(3),
            };

            _cache.Set(cacheKey, products, cacheOptions);
            _cacheKeys.Add(cacheKey);

            return products;
        }

        private List<Product> GenerateProducts()
        {
            return new List<Product>
            {
                new() { Id = 1, Name = "Laptop", Price = 999.99m, Category = "Electronics", CreatedAt = DateTime.Now.AddDays(-10) },
                new() { Id = 2, Name = "Mouse", Price = 29.99m, Category = "Electronics", CreatedAt = DateTime.Now.AddDays(-5) },
                new() { Id = 3, Name = "Keyboard", Price = 79.99m, Category = "Electronics", CreatedAt = DateTime.Now.AddDays(-3) },
                new() { Id = 4, Name = "Book", Price = 19.99m, Category = "Education", CreatedAt = DateTime.Now.AddDays(-7) },
                new() { Id = 5, Name = "Pen", Price = 2.99m, Category = "Stationery", CreatedAt = DateTime.Now.AddDays(-2) }
            };
        }


    }
}
