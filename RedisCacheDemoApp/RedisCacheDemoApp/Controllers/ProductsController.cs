using Microsoft.AspNetCore.Mvc;
using RedisCacheDemoApp.Models;
using RedisCacheDemoApp.Services;
namespace RedisCacheDemoApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;

        public ProductsController(IProductService productService)
        {
            _productService = productService;
        }

        /// <summary>
        /// Get all products - demonstrates Redis caching with cache info
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<object>> GetProducts()
        {
            var (products, cacheInfo) = await _productService.GetProductsAsync();

            return Ok(new
            {
                Products = products,
                CacheInfo = cacheInfo,
                TotalCount = products.Count,
                Timestamp = DateTime.Now
            });
        }

        /// <summary>
        /// Get product by ID - demonstrates individual item Redis caching
        /// </summary>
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
        /// Get products by category - demonstrates query-based Redis caching
        /// </summary>
        [HttpGet("category/{category}")]
        public async Task<ActionResult<List<Product>>> GetProductsByCategory(string category)
        {
            var products = await _productService.GetProductsByCategoryAsync(category);
            return Ok(new
            {
                Products = products,
                Category = category,
                Count = products.Count,
                Timestamp = DateTime.Now
            });
        }

        /// <summary>
        /// Create new product - demonstrates cache invalidation
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<Product>> CreateProduct([FromBody] Product product)
        {
            var createdProduct = await _productService.CreateProductAsync(product);
            return CreatedAtAction(nameof(GetProduct), new { id = createdProduct.Id }, createdProduct);
        }

        /// <summary>
        /// Update product - demonstrates cache refresh
        /// </summary>
        [HttpPut("{id}")]
        public async Task<ActionResult<Product>> UpdateProduct(int id, [FromBody] Product product)
        {
            product.Id = id;
            var updatedProduct = await _productService.UpdateProductAsync(product);
            return Ok(updatedProduct);
        }

        /// <summary>
        /// Delete product - demonstrates cache removal
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteProduct(int id)
        {
            await _productService.DeleteProductAsync(id);
            return NoContent();
        }

        /// <summary>
        /// Clear all products cache - demonstrates bulk cache invalidation
        /// </summary>
        [HttpDelete("cache")]
        public async Task<ActionResult> ClearProductsCache()
        {
            await _productService.ClearProductsCacheAsync();
            return Ok(new { Message = "All products cache cleared successfully" });
        }

        /// <summary>
        /// Get current cache keys - for demonstration purposes
        /// </summary>
        [HttpGet("cache/keys")]
        public async Task<ActionResult<List<string>>> GetCacheKeys()
        {
            var keys = await _productService.GetCacheKeysAsync();
            return Ok(new
            {
                Keys = keys,
                Count = keys.Count,
                Timestamp = DateTime.Now
            });
        }
    }
}
