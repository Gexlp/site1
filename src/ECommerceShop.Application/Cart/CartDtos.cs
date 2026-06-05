namespace ECommerceShop.Application.Cart;

public record CartItemDto(
    Guid Id,
    Guid VariantId,
    string ProductName,
    string VariantName,
    decimal UnitPrice,
    int Quantity,
    int StockQuantity,
    string? ImageUrl);

public record CartDto(Guid CartId, IReadOnlyList<CartItemDto> Items, decimal Total);
