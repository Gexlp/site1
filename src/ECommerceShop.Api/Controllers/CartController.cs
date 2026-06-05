using ECommerceShop.Application.Cart;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ECommerceShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CartController : ControllerBase
{
    private readonly ICartService _cart;

    public CartController(ICartService cart)
    {
        _cart = cart;
    }

    [HttpGet("{cartId:guid}")]
    public async Task<IActionResult> Get(Guid cartId, CancellationToken cancellationToken)
    {
        var cart = await _cart.GetCartAsync(cartId, cancellationToken);
        return Ok(cart);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromQuery] Guid? cartId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await _cart.GetOrCreateCartIdAsync(cartId, userId, cancellationToken);
        return result.Success ? Ok(new { cartId = result.Value }) : BadRequest(new { error = result.Error });
    }

    [Authorize]
    [HttpPost("merge")]
    public async Task<IActionResult> Merge([FromQuery] Guid guestCartId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        await _cart.MergeGuestCartAsync(guestCartId, userId, cancellationToken);
        var result = await _cart.GetOrCreateCartIdAsync(null, userId, cancellationToken);
        return result.Success ? Ok(new { cartId = result.Value }) : BadRequest(new { error = result.Error });
    }

    [HttpPost("{cartId:guid}/items")]
    public async Task<IActionResult> AddItem(Guid cartId, [FromBody] AddCartItemRequest request, CancellationToken cancellationToken)
    {
        var result = await _cart.AddItemAsync(cartId, request.VariantId, request.Quantity, cancellationToken);
        return result.Success ? NoContent() : BadRequest(new { error = result.Error });
    }

    [HttpPut("{cartId:guid}/items/{cartItemId:guid}")]
    public async Task<IActionResult> UpdateItem(
        Guid cartId,
        Guid cartItemId,
        [FromBody] UpdateCartItemRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _cart.UpdateItemQuantityAsync(cartId, cartItemId, request.Quantity, cancellationToken);
        return result.Success ? NoContent() : BadRequest(new { error = result.Error });
    }

    [HttpDelete("{cartId:guid}/items/{cartItemId:guid}")]
    public async Task<IActionResult> RemoveItem(Guid cartId, Guid cartItemId, CancellationToken cancellationToken)
    {
        var result = await _cart.RemoveItemAsync(cartId, cartItemId, cancellationToken);
        return result.Success ? NoContent() : BadRequest(new { error = result.Error });
    }

    public record AddCartItemRequest(Guid VariantId, int Quantity);
    public record UpdateCartItemRequest(int Quantity);
}
