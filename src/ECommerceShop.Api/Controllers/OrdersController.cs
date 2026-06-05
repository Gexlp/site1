using ECommerceShop.Infrastructure.Data;
using ECommerceShop.Application.Orders;
using ECommerceShop.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ECommerceShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;
    private readonly ApplicationDbContext _db;

    public OrdersController(IOrderService orders, ApplicationDbContext db)
    {
        _orders = orders;
        _db = db;
    }

    [HttpGet("debug-whoami")]
    public IActionResult DebugWhoAmI()
    {
        var isAuth = User.Identity?.IsAuthenticated ?? false;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var claims = User.Claims.Select(c => $"{c.Type}={c.Value}").ToList();
        return Ok(new { isAuthenticated = isAuth, userId, claims });
    }

    [Authorize(AuthenticationSchemes = "Bearer")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderBody request, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var createRequest = new CreateOrderRequest(
            request.CartId,
            request.CustomerName,
            request.CustomerEmail,
            request.ShippingAddress,
            request.ShippingMethod,
            request.Comment,
            userId);

        var result = await _orders.CreateOrderAsync(createRequest, cancellationToken);
        return result.Success ? Ok(new { orderId = result.Value }) : BadRequest(new { error = result.Error });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var order = await _orders.GetOrderAsync(id, userId, isAdmin, cancellationToken);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpPost("guest-list")]
    public async Task<IActionResult> GuestList([FromBody] List<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0) return Ok(Array.Empty<OrderSummaryDto>());
        var orders = await _orders.GetGuestOrdersAsync(ids, cancellationToken);
        return Ok(orders);
    }

    [Authorize(AuthenticationSchemes = "Bearer")]
    [HttpGet("my")]
    public async Task<IActionResult> MyOrders(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var orders = await _orders.GetOrdersForUserAsync(userId, cancellationToken);
        return Ok(orders);
    }

    [HttpGet("debug-orders")]
    public async Task<IActionResult> DebugOrders()
    {
        var data = await _db.Orders.AsNoTracking()
            .Select(o => new { o.Id, o.UserId, o.CustomerEmail, o.CustomerName, o.TotalAmount })
            .ToListAsync();
        return Ok(data);
    }

    [HttpPost("debug-fix-stock")]
    public async Task<IActionResult> DebugFixStock()
    {
        var variants = await _db.ProductVariants.ToListAsync();
        foreach (var v in variants)
            v.StockQuantity = 100;
        await _db.SaveChangesAsync();
        return Ok(new { updated = variants.Count, variants = variants.Select(v => new { v.Id, v.Sku, v.StockQuantity }) });
    }

    [Authorize(AuthenticationSchemes = "Bearer", Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> AdminList(CancellationToken cancellationToken)
    {
        var orders = await _orders.GetOrdersForAdminAsync(cancellationToken);
        return Ok(orders);
    }

    public record CreateOrderBody(
        Guid CartId,
        string CustomerName,
        string CustomerEmail,
        string ShippingAddress,
        string ShippingMethod,
        string? Comment);
}
