namespace ECommerceShop.Application.Catalog;

public record CategoryDto(Guid Id, string Name, string Slug);

public record ProductImageDto(Guid Id, string Url, bool IsPrimary);

public record ProductVariantDto(Guid Id, string Sku, string Name, decimal Price, int StockQuantity);

public record ProductListItemDto(
    Guid Id,
    string Name,
    string Slug,
    string CategoryName,
    decimal MinPrice,
    string? PrimaryImageUrl,
    Guid? FirstVariantId);

public record ProductDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string CategoryName,
    IReadOnlyList<ProductImageDto> Images,
    IReadOnlyList<ProductVariantDto> Variants);

public class CategoryEditDto
{
    public Guid? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public bool IsPublished { get; set; } = true;
}

public class ProductEditDto
{
    public Guid? Id { get; set; }
    public Guid CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsPublished { get; set; } = true;
}

public class ProductVariantEditDto
{
    public Guid? Id { get; set; }
    public Guid ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public bool IsActive { get; set; } = true;
}
