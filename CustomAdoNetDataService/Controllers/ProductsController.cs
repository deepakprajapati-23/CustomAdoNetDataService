using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using CustomAdoNetDataService.Data;
using CustomAdoNetDataService.Models;

namespace CustomAdoNetDataService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private const string CacheKey = "all-products";
    private readonly ProductRepository _repository;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _configuration;

    public ProductsController(ProductRepository repository, IMemoryCache cache, IConfiguration configuration)
    {
        _repository = repository;
        _cache = cache;
        _configuration = configuration;
    }

    // GET api/products: disconnected retrieval with caching.
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (!_cache.TryGetValue(CacheKey, out List<Product>? products))
        {
            products = await _repository.GetAllProductsDisconnectedAsync();
            int minutes = _configuration.GetValue<int>("CacheSettings:ExpirationMinutes", 5);
            _cache.Set(CacheKey, products, TimeSpan.FromMinutes(Math.Max(1, minutes)));
        }
        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await _repository.GetProductByIdAsync(id);
        return product is null ? NotFound(new { message = "Product not found." }) : Ok(product);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Product product)
    {
        if (!IsValid(product)) return BadRequest(new { message = "Enter valid product details." });
        int id = await _repository.AddProductAsync(product);
        _cache.Remove(CacheKey);
        product.ProductId = id;
        return CreatedAtAction(nameof(GetById), new { id }, product);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Product product)
    {
        if (!IsValid(product)) return BadRequest(new { message = "Enter valid product details." });
        if (!await _repository.UpdateProductAsync(id, product))
            return NotFound(new { message = "Product not found." });
        _cache.Remove(CacheKey);
        return Ok(new { message = "Product updated successfully." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _repository.DeleteProductAsync(id))
            return NotFound(new { message = "Product not found." });
        _cache.Remove(CacheKey);
        return Ok(new { message = "Product deleted successfully." });
    }

    private static bool IsValid(Product p) =>
        !string.IsNullOrWhiteSpace(p.Name) && p.Name.Length <= 100 && p.Price >= 0 && p.Stock >= 0;
}
