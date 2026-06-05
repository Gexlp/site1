using ECommerceShop.Application.Catalog;
using ECommerceShop.Application.Common;
using ECommerceShop.Domain.Entities;
using ECommerceShop.Infrastructure.Data;
using ECommerceShop.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;

namespace ECommerceShop.Infrastructure.Services;

public class CatalogService : ICatalogService
{
    private readonly ApplicationDbContext _db;
    private readonly IImageStorage _imageStorage;

    public CatalogService(ApplicationDbContext db, IImageStorage imageStorage)
    {
        _db = db;
        _imageStorage = imageStorage;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Categories
            .AsNoTracking()
            .Where(c => c.IsPublished)
            .OrderBy(c => c.SortOrder)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProductListItemDto>> GetProductsAsync(Guid? categoryId, string? search, CancellationToken cancellationToken = default)
    {
        var query = _db.Products.AsNoTracking().Where(p => p.IsPublished);

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term) || p.Description!.ToLower().Contains(term));
        }

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new ProductListItemDto(
                p.Id,
                p.Name,
                p.Slug,
                p.Category.Name,
                p.Variants.Where(v => v.IsActive).Min(v => (decimal?)v.Price) ?? 0,
                p.Images.Where(i => i.IsPrimary).Select(i => i.Url).FirstOrDefault()
                    ?? p.Images.OrderBy(i => i.SortOrder).Select(i => i.Url).FirstOrDefault(),
                p.Variants.Where(v => v.IsActive).OrderBy(v => v.Price).Select(v => (Guid?)v.Id).FirstOrDefault()))
            .ToListAsync(cancellationToken);
    }

    public async Task<ProductDetailDto?> GetProductBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Images)
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsPublished, cancellationToken);

        return product is null ? null : MapDetail(product);
    }

    public async Task<ProductDetailDto?> GetProductByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Images)
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        return product is null ? null : MapDetail(product);
    }

    public async Task<IReadOnlyList<CategoryEditDto>> GetCategoriesForAdminAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Categories.AsNoTracking()
            .OrderBy(c => c.SortOrder)
            .Select(c => new CategoryEditDto
            {
                Id = c.Id,
                Name = c.Name,
                Slug = c.Slug,
                Description = c.Description,
                SortOrder = c.SortOrder,
                IsPublished = c.IsPublished
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<Result<Guid>> SaveCategoryAsync(CategoryEditDto dto, CancellationToken cancellationToken = default)
    {
        Category entity;
        if (dto.Id.HasValue)
        {
            entity = await _db.Categories.FirstOrDefaultAsync(c => c.Id == dto.Id.Value, cancellationToken);
            if (entity is null)
            {
                return Result<Guid>.Fail("Category not found.");
            }
        }
        else
        {
            entity = new Category { Id = Guid.NewGuid(), CreatedAt = DateTime.UtcNow };
        }

        entity.Name = dto.Name.Trim();
        entity.Slug = string.IsNullOrWhiteSpace(dto.Slug) ? SlugHelper.Generate(entity.Name) : dto.Slug.Trim().ToLowerInvariant();
        entity.Description = dto.Description;
        entity.SortOrder = dto.SortOrder;
        entity.IsPublished = dto.IsPublished;

        if (!dto.Id.HasValue)
        {
            _db.Categories.Add(entity);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<Guid>.Ok(entity.Id);
    }

    public async Task<Result> DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _db.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return Result.Fail("Category not found.");
        }

        if (category.Products.Any())
        {
            return Result.Fail("Cannot delete category with products.");
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }

    public async Task<IReadOnlyList<ProductEditDto>> GetProductsForAdminAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Products.AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new ProductEditDto
            {
                Id = p.Id,
                CategoryId = p.CategoryId,
                Name = p.Name,
                Slug = p.Slug,
                Description = p.Description,
                IsPublished = p.IsPublished
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<Result<Guid>> SaveProductAsync(ProductEditDto dto, CancellationToken cancellationToken = default)
    {
        Product entity;
        if (dto.Id.HasValue)
        {
            entity = await _db.Products.FirstOrDefaultAsync(p => p.Id == dto.Id.Value, cancellationToken);
            if (entity is null)
            {
                return Result<Guid>.Fail("Product not found.");
            }
        }
        else
        {
            entity = new Product { Id = Guid.NewGuid(), CreatedAt = DateTime.UtcNow };
        }

        entity.CategoryId = dto.CategoryId;
        entity.Name = dto.Name.Trim();
        entity.Slug = string.IsNullOrWhiteSpace(dto.Slug) ? SlugHelper.Generate(entity.Name) : dto.Slug.Trim().ToLowerInvariant();
        entity.Description = dto.Description;
        entity.IsPublished = dto.IsPublished;
        entity.UpdatedAt = DateTime.UtcNow;

        if (!dto.Id.HasValue)
        {
            _db.Products.Add(entity);

            var defaultVariant = new ProductVariant
            {
                Id = Guid.NewGuid(),
                ProductId = entity.Id,
                Sku = SlugHelper.Generate(entity.Name).ToUpperInvariant(),
                Name = entity.Name,
                Price = 0,
                StockQuantity = 0,
                IsActive = true
            };
            _db.ProductVariants.Add(defaultVariant);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<Guid>.Ok(entity.Id);
    }

    public async Task<Result> DeleteProductAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products
            .Include(p => p.Variants)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null)
        {
            return Result.Fail("Product not found.");
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }

    public async Task<IReadOnlyList<ProductVariantEditDto>> GetVariantsForAdminAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        return await _db.ProductVariants.AsNoTracking()
            .Where(v => v.ProductId == productId)
            .OrderBy(v => v.Name)
            .Select(v => new ProductVariantEditDto
            {
                Id = v.Id,
                ProductId = v.ProductId,
                Sku = v.Sku,
                Name = v.Name,
                Price = v.Price,
                StockQuantity = v.StockQuantity,
                IsActive = v.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<Result<Guid>> SaveVariantAsync(ProductVariantEditDto dto, CancellationToken cancellationToken = default)
    {
        var productExists = await _db.Products.AnyAsync(p => p.Id == dto.ProductId, cancellationToken);
        if (!productExists)
        {
            return Result<Guid>.Fail("Product not found.");
        }

        ProductVariant entity;
        if (dto.Id.HasValue)
        {
            entity = await _db.ProductVariants.FirstOrDefaultAsync(v => v.Id == dto.Id.Value, cancellationToken);
            if (entity is null)
            {
                return Result<Guid>.Fail("Variant not found.");
            }
        }
        else
        {
            entity = new ProductVariant { Id = Guid.NewGuid() };
        }

        entity.ProductId = dto.ProductId;
        entity.Sku = dto.Sku.Trim();
        entity.Name = dto.Name.Trim();
        entity.Price = dto.Price;
        entity.StockQuantity = dto.StockQuantity;
        entity.IsActive = dto.IsActive;

        if (!dto.Id.HasValue)
        {
            _db.ProductVariants.Add(entity);
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Result<Guid>.Fail("SKU must be unique.");
        }

        return Result<Guid>.Ok(entity.Id);
    }

    public async Task<Result> DeleteVariantAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var variant = await _db.ProductVariants.FirstOrDefaultAsync(v => v.Id == id, cancellationToken);
        if (variant is null)
        {
            return Result.Fail("Variant not found.");
        }

        _db.ProductVariants.Remove(variant);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }

    public async Task<Result<string>> AddProductImageAsync(Guid productId, Stream fileStream, string fileName, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return Result<string>.Fail("Product not found.");
        }

        if (product.Images.Count >= 10)
        {
            return Result<string>.Fail("Maximum 10 images per product.");
        }

        var url = await _imageStorage.SaveProductImageAsync(productId, fileStream, fileName, cancellationToken);
        var isPrimary = !product.Images.Any();

        _db.ProductImages.Add(new ProductImage
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            Url = url,
            SortOrder = product.Images.Count,
            IsPrimary = isPrimary
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Result<string>.Ok(url);
    }

    public async Task<IReadOnlyList<ProductImageDto>> GetProductImagesAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        return await _db.ProductImages.AsNoTracking()
            .Where(i => i.ProductId == productId)
            .OrderBy(i => i.SortOrder)
            .Select(i => new ProductImageDto(i.Id, i.Url, i.IsPrimary))
            .ToListAsync(cancellationToken);
    }

    public async Task<Result> DeleteProductImagesAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var images = await _db.ProductImages
            .Where(i => i.ProductId == productId)
            .ToListAsync(cancellationToken);

        foreach (var img in images)
        {
            await _imageStorage.DeleteProductImageAsync(img.Url, cancellationToken);
        }

        _db.ProductImages.RemoveRange(images);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }

    public async Task<Result<string>> ReplaceProductImageAsync(Guid productId, Stream fileStream, string fileName, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return Result<string>.Fail("Product not found.");
        }

        await _imageStorage.DeleteAllProductImagesAsync(productId, cancellationToken);
        _db.ProductImages.RemoveRange(product.Images);

        var url = await _imageStorage.SaveProductImageAsync(productId, fileStream, fileName, cancellationToken);
        _db.ProductImages.Add(new ProductImage
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            Url = url,
            SortOrder = 0,
            IsPrimary = true
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Result<string>.Ok(url);
    }

    public async Task<Result> DeleteProductImageByIdAsync(Guid imageId, CancellationToken cancellationToken = default)
    {
        var image = await _db.ProductImages.FirstOrDefaultAsync(i => i.Id == imageId, cancellationToken);
        if (image is null)
        {
            return Result.Fail("Image not found.");
        }

        await _imageStorage.DeleteProductImageAsync(image.Url, cancellationToken);
        _db.ProductImages.Remove(image);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }

    public async Task<Result> SetPrimaryImageAsync(Guid imageId, CancellationToken cancellationToken = default)
    {
        var image = await _db.ProductImages.Include(i => i.Product).FirstOrDefaultAsync(i => i.Id == imageId, cancellationToken);
        if (image is null)
        {
            return Result.Fail("Image not found.");
        }

        var others = await _db.ProductImages.Where(i => i.ProductId == image.ProductId && i.Id != imageId).ToListAsync(cancellationToken);
        foreach (var other in others)
        {
            other.IsPrimary = false;
        }

        image.IsPrimary = true;
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }

    private static ProductDetailDto MapDetail(Product product)
    {
        return new ProductDetailDto(
            product.Id,
            product.Name,
            product.Slug,
            product.Description,
            product.Category.Name,
            product.Images.OrderBy(i => i.SortOrder).Select(i => new ProductImageDto(i.Id, i.Url, i.IsPrimary)).ToList(),
            product.Variants.Where(v => v.IsActive).OrderBy(v => v.Price)
                .Select(v => new ProductVariantDto(v.Id, v.Sku, v.Name, v.Price, v.StockQuantity)).ToList());
    }
}
