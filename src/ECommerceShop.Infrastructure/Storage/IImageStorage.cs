namespace ECommerceShop.Infrastructure.Storage;

public interface IImageStorage
{
    Task<string> SaveProductImageAsync(Guid productId, Stream content, string fileName, CancellationToken cancellationToken = default);
    Task DeleteProductImageAsync(string url, CancellationToken cancellationToken = default);
    Task DeleteAllProductImagesAsync(Guid productId, CancellationToken cancellationToken = default);
}
