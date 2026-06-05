using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ECommerceShop.Infrastructure.Storage;

public class LocalImageStorage : IImageStorage
{
    private readonly string _uploadRoot;
    private readonly ILogger<LocalImageStorage> _logger;

    public LocalImageStorage(IConfiguration configuration, IWebHostEnvironment environment, ILogger<LocalImageStorage> logger)
    {
        var configured = configuration["Uploads:RootPath"];
        _uploadRoot = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(environment.ContentRootPath, "..", "..", "uploads", "products")
            : Path.Combine(configured, "products");

        _uploadRoot = Path.GetFullPath(_uploadRoot);
        _logger = logger;
        Directory.CreateDirectory(_uploadRoot);
    }

    public async Task<string> SaveProductImageAsync(Guid productId, Stream content, string fileName, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(extension))
        {
            extension = ".jpg";
        }

        var safeExtension = extension.ToLowerInvariant();
        if (safeExtension is not ".jpg" and not ".jpeg" and not ".png" and not ".webp" and not ".gif")
        {
            throw new InvalidOperationException("Unsupported image format.");
        }

        var productFolder = Path.Combine(_uploadRoot, productId.ToString("N"));
        Directory.CreateDirectory(productFolder);

        var storedName = $"{Guid.NewGuid():N}{safeExtension}";
        var fullPath = Path.Combine(productFolder, storedName);

        await using var fileStream = File.Create(fullPath);
        await content.CopyToAsync(fileStream, cancellationToken);

        var relativeUrl = $"/uploads/products/{productId:N}/{storedName}";
        _logger.LogInformation("Saved product image to {Path}", relativeUrl);
        return relativeUrl;
    }

    public Task DeleteProductImageAsync(string url, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith("/uploads/"))
        {
            return Task.CompletedTask;
        }

        var relativePath = url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(_uploadRoot, "..", relativePath);
        fullPath = Path.GetFullPath(fullPath);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            _logger.LogInformation("Deleted product image {Path}", url);
        }

        return Task.CompletedTask;
    }

    public Task DeleteAllProductImagesAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var productFolder = Path.Combine(_uploadRoot, productId.ToString("N"));
        if (Directory.Exists(productFolder))
        {
            Directory.Delete(productFolder, recursive: true);
            _logger.LogInformation("Deleted all images for product {ProductId}", productId);
        }

        return Task.CompletedTask;
    }
}
