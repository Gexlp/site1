using ECommerceShop.Application.Catalog;
using ECommerceShop.Application.Cart;
using ECommerceShop.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace ECommerceShop.Web.Pages;

public class ProductModel : PageModel
{
    private readonly ICatalogService _catalog;
    private readonly ICartService _cart;
    private readonly CartCookieService _cartCookie;

    public ProductModel(ICatalogService catalog, ICartService cart, CartCookieService cartCookie)
    {
        _catalog = catalog;
        _cart = cart;
        _cartCookie = cartCookie;
    }

    public ProductDetailDto? Product { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string Slug { get; set; } = string.Empty;

    [BindProperty]
    public Guid SelectedVariantId { get; set; }

    [BindProperty]
    public int Quantity { get; set; } = 1;

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Product = await _catalog.GetProductBySlugAsync(Slug, cancellationToken);
        return Product is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostAddToCartAsync(CancellationToken cancellationToken)
    {
        Product = await _catalog.GetProductBySlugAsync(Slug, cancellationToken);
        if (Product is null)
        {
            return NotFound();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var cartId = _cartCookie.GetCartId();
        var cartResult = await _cart.GetOrCreateCartIdAsync(cartId, userId, cancellationToken);
        if (!cartResult.Success)
        {
            ErrorMessage = cartResult.Error;
            return Page();
        }

        _cartCookie.SetCartId(cartResult.Value);

        var addResult = await _cart.AddItemAsync(cartResult.Value, SelectedVariantId, Quantity, cancellationToken);
        if (!addResult.Success)
        {
            ErrorMessage = addResult.Error;
            return Page();
        }

        return RedirectToPage("/Cart/Index");
    }
}
