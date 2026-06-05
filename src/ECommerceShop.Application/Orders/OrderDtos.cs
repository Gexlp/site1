using ECommerceShop.Domain.Enums;

namespace ECommerceShop.Application.Orders;

public record OrderLineDto(string Sku, string ProductName, string VariantName, decimal UnitPrice, int Quantity, decimal LineTotal);

public record OrderSummaryDto(Guid Id, DateTime CreatedAt, OrderStatus Status, decimal TotalAmount, int ItemCount);

public record OrderDetailDto(
    Guid Id,
    DateTime CreatedAt,
    OrderStatus Status,
    string CustomerName,
    string CustomerEmail,
    string ShippingAddress,
    string ShippingMethod,
    string? Comment,
    decimal TotalAmount,
    IReadOnlyList<OrderLineDto> Lines);

public record CreateOrderRequest(
    Guid CartId,
    string CustomerName,
    string CustomerEmail,
    string ShippingAddress,
    string ShippingMethod,
    string? Comment,
    string? UserId);

public record AdminOrderListItemDto(
    Guid Id,
    DateTime CreatedAt,
    OrderStatus Status,
    string CustomerName,
    string CustomerEmail,
    decimal TotalAmount);
