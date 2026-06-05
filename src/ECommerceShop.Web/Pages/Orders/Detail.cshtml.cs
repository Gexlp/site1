using ECommerceShop.Application.Orders;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace ECommerceShop.Web.Pages.Orders;

public class DetailModel : PageModel
{
    private readonly IOrderService _orders;

    public DetailModel(IOrderService orders)
    {
        _orders = orders;
    }

    public OrderDetailDto? Order { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Order = await _orders.GetOrderAsync(id, userId, isAdmin: false, cancellationToken);
        return Order is null ? NotFound() : Page();
    }
}
