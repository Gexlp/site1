using ECommerceShop.Application.Common;

namespace ECommerceShop.Application.Catalog;

public interface ICatalogService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductListItemDto>> GetProductsAsync(Guid? categoryId, string? search, CancellationToken cancellationToken = default);
    Task<ProductDetailDto?> GetProductBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<ProductDetailDto?> GetProductByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CategoryEditDto>> GetCategoriesForAdminAsync(CancellationToken cancellationToken = default);
    Task<Result<Guid>> SaveCategoryAsync(CategoryEditDto dto, CancellationToken cancellationToken = default);
    Task<Result> DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductEditDto>> GetProductsForAdminAsync(CancellationToken cancellationToken = default);
    Task<Result<Guid>> SaveProductAsync(ProductEditDto dto, CancellationToken cancellationToken = default);
    Task<Result> DeleteProductAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductVariantEditDto>> GetVariantsForAdminAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<Result<Guid>> SaveVariantAsync(ProductVariantEditDto dto, CancellationToken cancellationToken = default);
    Task<Result> DeleteVariantAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<string>> AddProductImageAsync(Guid productId, Stream fileStream, string fileName, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductImageDto>> GetProductImagesAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<Result> DeleteProductImagesAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<Result<string>> ReplaceProductImageAsync(Guid productId, Stream fileStream, string fileName, CancellationToken cancellationToken = default);
    Task<Result> DeleteProductImageByIdAsync(Guid imageId, CancellationToken cancellationToken = default);
    Task<Result> SetPrimaryImageAsync(Guid imageId, CancellationToken cancellationToken = default);
}
