using InMemoryCacheApp.Models;
using InMemoryCacheApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace InMemoryCacheApp.Controllers;

[ApiController]
[Route("/api/[controller]")]
public class ProductsController:ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService= productService;
    }


    [HttpGet]
    public async Task<ActionResult<object>> GetProducts()
    {
        var (products, cacheInfo) = await _productService.GetProductsAsync();

        return Ok(new 
        {
            Products=products,
            CacheInfo=cacheInfo,
            TotalCount=products.Count(),
            Timestamp=DateTime.Now
        });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<object>> GetProduct(int id)
    {
        var (product, cacheInfo) = await _productService.GetProductByIdAsync(id);

        if (product == null)
            return NotFound($"Product with ID {id} not found");

        return Ok(new
        {
            Product = product,
            CacheInfo = cacheInfo,
            Timestamp = DateTime.Now
        });
    }

    /// <summary>
    /// Get products by category - demonstrates query-based caching
    /// </summary>
    [HttpGet("category/{category}")]
    public async Task<ActionResult<List<Product>>> GetProductsByCategory(string category)
    {
        var products = await _productService.GetProductsByCategoryAsync(category);
        return Ok(products);
    }

    /// <summary>
    /// Clear all products cache - demonstrates cache invalidation
    /// </summary>
    [HttpDelete("cache")]
    public ActionResult ClearProductsCache()
    {
        _productService.ClearProductsCache();
        return Ok(new { Message = "Products cache cleared successfully" });
    }

    /// <summary>
    /// Clear specific product cache
    /// </summary>
    [HttpDelete("{id}/cache")]
    public ActionResult ClearProductCache(int id)
    {
        _productService.ClearProductCache(id);
        return Ok(new { Message = $"Product {id} cache cleared successfully" });
    }

    /// <summary>
    /// Get current cache keys - for demonstration purposes
    /// </summary>
    [HttpGet("cache/keys")]
    public ActionResult<List<string>> GetCacheKeys()
    {
        var keys = _productService.GetCacheKeys();
        return Ok(keys);
    }


}
