using ECommerceShop.Application.Cart;
using ECommerceShop.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace ECommerceShop.Web.Pages.Cart;

public class IndexModel : PageModel
{
    private readonly ICartService _cart;
    private readonly CartCookieService _cartCookie;

    public IndexModel(ICartService cart, CartCookieService cartCookie)
    {
        _cart = cart;
        _cartCookie = cartCookie;
    }

    public CartDto? Cart { get; private set; }
    public string? Message { get; private set; }

    private async Task<Guid?> EnsureCartAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var existing = _cartCookie.GetCartId();
        var result = await _cart.GetOrCreateCartIdAsync(existing, userId, cancellationToken);
        if (!result.Success)
        {
            return null;
        }

        _cartCookie.SetCartId(result.Value!);
        return result.Value;
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var cartId = await EnsureCartAsync(cancellationToken);
        if (cartId is null)
        {
            return Page();
        }

        Cart = await _cart.GetCartAsync(cartId.Value, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(Guid cartItemId, int quantity, CancellationToken cancellationToken)
    {
        var cartId = await EnsureCartAsync(cancellationToken);
        if (cartId is null)
        {
            return RedirectToPage();
        }

        var result = await _cart.UpdateItemQuantityAsync(cartId.Value, cartItemId, quantity, cancellationToken);
        Message = result.Success ? null : result.Error;
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveAsync(Guid cartItemId, CancellationToken cancellationToken)
    {
        var cartId = await EnsureCartAsync(cancellationToken);
        if (cartId is null)
        {
            return RedirectToPage();
        }

        await _cart.RemoveItemAsync(cartId.Value, cartItemId, cancellationToken);
        return RedirectToPage();
    }
}
