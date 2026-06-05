using ECommerceShop.Application.Common;
using ECommerceShop.Domain.Enums;

namespace ECommerceShop.Application.Orders;

public interface IOrderService
{
    Task<Result<Guid>> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderSummaryDto>> GetOrdersForUserAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderSummaryDto>> GetGuestOrdersAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default);
    Task<OrderDetailDto?> GetOrderAsync(Guid orderId, string? userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminOrderListItemDto>> GetOrdersForAdminAsync(CancellationToken cancellationToken = default);
    Task<Result> UpdateOrderStatusAsync(Guid orderId, OrderStatus status, CancellationToken cancellationToken = default);
}
