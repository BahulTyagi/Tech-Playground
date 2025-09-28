using RedisCacheDemoApp.Models;

namespace RedisCacheDemoApp.Services;

public interface IProductService
{
    Task<(List<Product> products, CacheInfo cacheInfo)> GetProductsAsync();
    Task<(Product? product, CacheInfo cacheInfo)> GetProductByIdAsync(int id);
    Task<List<Product>> GetProductsByCategoryAsync(string category);
    Task<Product> CreateProductAsync(Product product);
    Task<Product> UpdateProductAsync(Product product);
    Task DeleteProductAsync(int id);
    Task ClearProductsCacheAsync();
    Task<List<string>> GetCacheKeysAsync();
}
