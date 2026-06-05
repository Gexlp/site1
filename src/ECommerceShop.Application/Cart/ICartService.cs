using ECommerceShop.Application.Common;

namespace ECommerceShop.Application.Cart;

public interface ICartService
{
    Task<CartDto> GetCartAsync(Guid cartId, CancellationToken cancellationToken = default);
    Task<Result<Guid>> GetOrCreateCartIdAsync(Guid? existingCartId, string? userId, CancellationToken cancellationToken = default);
    Task<Result> AddItemAsync(Guid cartId, Guid variantId, int quantity, CancellationToken cancellationToken = default);
    Task<Result> UpdateItemQuantityAsync(Guid cartId, Guid cartItemId, int quantity, CancellationToken cancellationToken = default);
    Task<Result> RemoveItemAsync(Guid cartId, Guid cartItemId, CancellationToken cancellationToken = default);
    Task MergeGuestCartAsync(Guid guestCartId, string userId, CancellationToken cancellationToken = default);
}
