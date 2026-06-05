using System.ComponentModel.DataAnnotations;
using ECommerceShop.Application.Cart;
using ECommerceShop.Application.Orders;
using ECommerceShop.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace ECommerceShop.Web.Pages.Checkout;

public class IndexModel : PageModel
{
    private readonly ICartService _cart;
    private readonly IOrderService _orders;
    private readonly CartCookieService _cartCookie;

    public IndexModel(ICartService cart, IOrderService orders, CartCookieService cartCookie)
    {
        _cart = cart;
        _orders = orders;
        _cartCookie = cartCookie;
    }

    public CartDto? Cart { get; private set; }
    public string? ErrorMessage { get; private set; }

    [BindProperty]
    public CheckoutInput Input { get; set; } = new();

    public class CheckoutInput
    {
        [Required(ErrorMessage = "Укажите имя")]
        [Display(Name = "Имя")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Укажите email")]
        [EmailAddress]
        [Display(Name = "Email")]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Укажите адрес")]
        [Display(Name = "Адрес доставки")]
        public string ShippingAddress { get; set; } = string.Empty;

        [Display(Name = "Способ доставки")]
        public string ShippingMethod { get; set; } = "courier";

        [Display(Name = "Комментарий")]
        public string? Comment { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadCartAsync(cancellationToken);
        if (User.Identity?.IsAuthenticated == true)
        {
            Input.CustomerEmail = User.Identity?.Name ?? Input.CustomerEmail;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var cartId = await LoadCartAsync(cancellationToken);
        if (cartId is null || Cart is null || !Cart.Items.Any())
        {
            return RedirectToPage("/Cart/Index");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var request = new CreateOrderRequest(
            cartId.Value,
            Input.CustomerName,
            Input.CustomerEmail,
            Input.ShippingAddress,
            Input.ShippingMethod == "pickup" ? "Самовывоз" : "Курьер",
            Input.Comment,
            userId);

        var result = await _orders.CreateOrderAsync(request, cancellationToken);
        if (!result.Success)
        {
            ErrorMessage = result.Error;
            return Page();
        }

        return RedirectToPage("/Orders/Detail", new { id = result.Value! });
    }

    private async Task<Guid?> LoadCartAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var existing = _cartCookie.GetCartId();
        var cartResult = await _cart.GetOrCreateCartIdAsync(existing, userId, cancellationToken);
        if (!cartResult.Success)
        {
            return null;
        }

        _cartCookie.SetCartId(cartResult.Value);
        Cart = await _cart.GetCartAsync(cartResult.Value, cancellationToken);
        return cartResult.Value;
    }
}
