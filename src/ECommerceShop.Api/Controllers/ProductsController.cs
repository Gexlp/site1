using ECommerceShop.Application.Catalog;
using ECommerceShop.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerceShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly ICatalogService _catalog;
    private readonly ApplicationDbContext _db;

    public ProductsController(ICatalogService catalog, ApplicationDbContext db)
    {
        _catalog = catalog;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] Guid? categoryId, [FromQuery] string? search, CancellationToken cancellationToken)
    {
        var products = await _catalog.GetProductsAsync(categoryId, search, cancellationToken);
        return Ok(products);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> GetBySlug(string slug, CancellationToken cancellationToken)
    {
        var product = await _catalog.GetProductBySlugAsync(slug, cancellationToken);
        return product is null ? NotFound() : Ok(product);
    }
}
