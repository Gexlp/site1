using ECommerceShop.Application.Cart;
using ECommerceShop.Application.Common;
using ECommerceShop.Domain.Entities;
using ECommerceShop.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerceShop.Infrastructure.Services;

public class CartService : ICartService
{
    private readonly ApplicationDbContext _db;

    public CartService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<CartDto> GetCartAsync(Guid cartId, CancellationToken cancellationToken = default)
    {
        var items = await _db.CartItems.AsNoTracking()
            .Where(i => i.CartId == cartId)
            .Select(i => new CartItemDto(
                i.Id,
                i.ProductVariantId,
                i.ProductVariant.Product.Name,
                i.ProductVariant.Name,
                i.ProductVariant.Price,
                i.Quantity,
                i.ProductVariant.StockQuantity,
                i.ProductVariant.Product.Images.Where(img => img.IsPrimary).Select(img => img.Url).FirstOrDefault()
                    ?? i.ProductVariant.Product.Images.OrderBy(img => img.SortOrder).Select(img => img.Url).FirstOrDefault()))
            .ToListAsync(cancellationToken);

        var total = items.Sum(i => i.UnitPrice * i.Quantity);
        return new CartDto(cartId, items, total);
    }

    public async Task<Result<Guid>> GetOrCreateCartIdAsync(Guid? existingCartId, string? userId, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(userId))
        {
            var userCartId = await _db.Carts.AsNoTracking()
                .Where(c => c.UserId == userId)
                .Select(c => c.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (existingCartId.HasValue)
            {
                var guestCartId = existingCartId.Value;
                var guestExists = await _db.Carts.AsNoTracking()
                    .AnyAsync(c => c.Id == guestCartId && c.UserId == null, cancellationToken);

                if (guestExists)
                {
                    if (userCartId != Guid.Empty && userCartId != guestCartId)
                    {
                        await MergeGuestCartAsync(guestCartId, userId, cancellationToken);
                        userCartId = await _db.Carts.AsNoTracking()
                            .Where(c => c.UserId == userId)
                            .Select(c => c.Id)
                            .FirstAsync(cancellationToken);
                    }
                    else if (userCartId == Guid.Empty)
                    {
                        await _db.Carts
                            .Where(c => c.Id == guestCartId && c.UserId == null)
                            .ExecuteUpdateAsync(
                                s => s
                                    .SetProperty(c => c.UserId, userId)
                                    .SetProperty(c => c.UpdatedAt, DateTime.UtcNow),
                                cancellationToken);
                        return Result<Guid>.Ok(guestCartId);
                    }
                }
            }

            if (userCartId != Guid.Empty)
            {
                return Result<Guid>.Ok(userCartId);
            }
        }

        if (existingCartId.HasValue)
        {
            var cartExists = await _db.Carts.AsNoTracking()
                .AnyAsync(c => c.Id == existingCartId.Value, cancellationToken);
            if (cartExists)
            {
                return Result<Guid>.Ok(existingCartId.Value);
            }
        }

        var cart = new Cart
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Carts.Add(cart);
        await _db.SaveChangesAsync(cancellationToken);
        return Result<Guid>.Ok(cart.Id);
    }

    public async Task<Result> AddItemAsync(Guid cartId, Guid variantId, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity < 1)
        {
            return Result.Fail("Quantity must be at least 1.");
        }

        var variant = await _db.ProductVariants.AsNoTracking()
            .Where(v => v.Id == variantId && v.IsActive)
            .Select(v => new { v.StockQuantity })
            .FirstOrDefaultAsync(cancellationToken);

        if (variant is null)
        {
            return Result.Fail("Product variant not found.");
        }

        if (variant.StockQuantity < quantity)
        {
            return Result.Fail("Not enough stock.");
        }

        var cartExists = await _db.Carts.AsNoTracking()
            .AnyAsync(c => c.Id == cartId, cancellationToken);
        if (!cartExists)
        {
            return Result.Fail("Cart not found.");
        }

        var existingItem = await _db.CartItems
            .FirstOrDefaultAsync(i => i.CartId == cartId && i.ProductVariantId == variantId, cancellationToken);

        if (existingItem is not null)
        {
            var newQty = existingItem.Quantity + quantity;
            if (variant.StockQuantity < newQty)
            {
                return Result.Fail("Not enough stock.");
            }

            existingItem.Quantity = newQty;
        }
        else
        {
            _db.CartItems.Add(new CartItem
            {
                Id = Guid.NewGuid(),
                CartId = cartId,
                ProductVariantId = variantId,
                Quantity = quantity
            });
        }

        await TouchCartAsync(cartId, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }

    public async Task<Result> UpdateItemQuantityAsync(Guid cartId, Guid cartItemId, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity < 1)
        {
            return await RemoveItemAsync(cartId, cartItemId, cancellationToken);
        }

        var item = await _db.CartItems
            .FirstOrDefaultAsync(i => i.Id == cartItemId && i.CartId == cartId, cancellationToken);

        if (item is null)
        {
            return Result.Fail("Cart item not found.");
        }

        var stock = await _db.ProductVariants.AsNoTracking()
            .Where(v => v.Id == item.ProductVariantId)
            .Select(v => v.StockQuantity)
            .FirstOrDefaultAsync(cancellationToken);

        if (stock < quantity)
        {
            return Result.Fail("Not enough stock.");
        }

        item.Quantity = quantity;
        await TouchCartAsync(cartId, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }

    public async Task<Result> RemoveItemAsync(Guid cartId, Guid cartItemId, CancellationToken cancellationToken = default)
    {
        var deleted = await _db.CartItems
            .Where(i => i.Id == cartItemId && i.CartId == cartId)
            .ExecuteDeleteAsync(cancellationToken);

        if (deleted == 0)
        {
            return Result.Fail("Cart item not found.");
        }

        await TouchCartAsync(cartId, cancellationToken);
        return Result.Ok();
    }

    public async Task MergeGuestCartAsync(Guid guestCartId, string userId, CancellationToken cancellationToken = default)
    {
        var guestItems = await _db.CartItems.AsNoTracking()
            .Where(i => i.CartId == guestCartId)
            .ToListAsync(cancellationToken);

        if (guestItems.Count == 0)
        {
            return;
        }

        var userCartResult = await GetOrCreateCartIdAsync(null, userId, cancellationToken);
        if (!userCartResult.Success)
        {
            return;
        }

        var userCartId = userCartResult.Value;

        foreach (var guestItem in guestItems)
        {
            var existing = await _db.CartItems
                .FirstOrDefaultAsync(
                    i => i.CartId == userCartId && i.ProductVariantId == guestItem.ProductVariantId,
                    cancellationToken);

            if (existing is not null)
            {
                existing.Quantity += guestItem.Quantity;
            }
            else
            {
                _db.CartItems.Add(new CartItem
                {
                    Id = Guid.NewGuid(),
                    CartId = userCartId,
                    ProductVariantId = guestItem.ProductVariantId,
                    Quantity = guestItem.Quantity
                });
            }
        }

        await _db.CartItems.Where(i => i.CartId == guestCartId).ExecuteDeleteAsync(cancellationToken);
        await _db.Carts.Where(c => c.Id == guestCartId).ExecuteDeleteAsync(cancellationToken);
        await TouchCartAsync(userCartId, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private Task<int> TouchCartAsync(Guid cartId, CancellationToken cancellationToken) =>
        _db.Carts
            .Where(c => c.Id == cartId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.UpdatedAt, DateTime.UtcNow), cancellationToken);
}
