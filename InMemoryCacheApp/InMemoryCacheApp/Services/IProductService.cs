

using InMemoryCacheApp.Models;

namespace InMemoryCacheApp.Services;

public interface IProductService
{
    public Task<(List<Product>, CacheInfo cacheinfo)> GetProductsAsync();
    public Task<(Product product, CacheInfo cacheinfo)> GetProductByIdAsync(int id);
    public Task<List<Product>> GetProductsByCategoryAsync(string category);
    public void ClearProductsCache();
    public void ClearProductCache(int id);
    public List<string> GetCacheKeys();

}
