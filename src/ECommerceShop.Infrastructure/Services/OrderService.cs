using ECommerceShop.Application.Common;
using ECommerceShop.Application.Orders;
using ECommerceShop.Domain.Entities;
using ECommerceShop.Domain.Enums;
using ECommerceShop.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerceShop.Infrastructure.Services;

public class OrderService : IOrderService
{
    private readonly ApplicationDbContext _db;

    public OrderService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<Result<Guid>> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        var cart = await _db.Carts
            .Include(c => c.Items)
            .ThenInclude(i => i.ProductVariant)
            .ThenInclude(v => v.Product)
            .FirstOrDefaultAsync(c => c.Id == request.CartId, cancellationToken);

        if (cart is null || cart.Items.Count == 0)
        {
            return Result<Guid>.Fail("Cart is empty.");
        }

        foreach (var item in cart.Items)
        {
            if (!item.ProductVariant.IsActive || item.ProductVariant.StockQuantity < item.Quantity)
            {
                return Result<Guid>.Fail($"Not enough stock for {item.ProductVariant.Product.Name} ({item.ProductVariant.Name}).");
            }
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            CustomerName = request.CustomerName.Trim(),
            CustomerEmail = request.CustomerEmail.Trim(),
            ShippingAddress = request.ShippingAddress.Trim(),
            ShippingMethod = request.ShippingMethod.Trim(),
            Comment = request.Comment,
            Status = OrderStatus.Submitted,
            CreatedAt = DateTime.UtcNow
        };

        decimal total = 0;
        foreach (var item in cart.Items)
        {
            var lineTotal = item.ProductVariant.Price * item.Quantity;
            total += lineTotal;

            order.Lines.Add(new OrderLine
            {
                Id = Guid.NewGuid(),
                ProductVariantId = item.ProductVariantId,
                Sku = item.ProductVariant.Sku,
                ProductName = item.ProductVariant.Product.Name,
                VariantName = item.ProductVariant.Name,
                UnitPrice = item.ProductVariant.Price,
                Quantity = item.Quantity
            });

            item.ProductVariant.StockQuantity -= item.Quantity;
        }

        order.TotalAmount = total;

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            _db.Orders.Add(order);
            _db.CartItems.RemoveRange(cart.Items);
            cart.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        return Result<Guid>.Ok(order.Id);
    }

    public async Task<IReadOnlyList<OrderSummaryDto>> GetOrdersForUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await _db.Orders.AsNoTracking()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderSummaryDto(
                o.Id,
                o.CreatedAt,
                o.Status,
                o.TotalAmount,
                o.Lines.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrderSummaryDto>> GetGuestOrdersAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default)
    {
        return await _db.Orders.AsNoTracking()
            .Where(o => ids.Contains(o.Id) && o.UserId == null)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderSummaryDto(
                o.Id,
                o.CreatedAt,
                o.Status,
                o.TotalAmount,
                o.Lines.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<OrderDetailDto?> GetOrderAsync(Guid orderId, string? userId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var query = _db.Orders.AsNoTracking().Include(o => o.Lines).Where(o => o.Id == orderId);
        if (!isAdmin)
        {
            query = string.IsNullOrEmpty(userId)
                ? query.Where(o => o.UserId == null)
                : query.Where(o => o.UserId == userId);
        }

        var order = await query.FirstOrDefaultAsync(cancellationToken);
        if (order is null)
        {
            return null;
        }

        return new OrderDetailDto(
            order.Id,
            order.CreatedAt,
            order.Status,
            order.CustomerName,
            order.CustomerEmail,
            order.ShippingAddress,
            order.ShippingMethod,
            order.Comment,
            order.TotalAmount,
            order.Lines.Select(l => new OrderLineDto(l.Sku, l.ProductName, l.VariantName, l.UnitPrice, l.Quantity, l.LineTotal)).ToList());
    }

    public async Task<IReadOnlyList<AdminOrderListItemDto>> GetOrdersForAdminAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Orders.AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new AdminOrderListItemDto(
                o.Id,
                o.CreatedAt,
                o.Status,
                o.CustomerName,
                o.CustomerEmail,
                o.TotalAmount))
            .ToListAsync(cancellationToken);
    }

    public async Task<Result> UpdateOrderStatusAsync(Guid orderId, OrderStatus status, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (order is null)
        {
            return Result.Fail("Order not found.");
        }

        order.Status = status;
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }
}
