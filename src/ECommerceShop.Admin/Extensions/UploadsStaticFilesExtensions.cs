using Microsoft.Extensions.FileProviders;

namespace ECommerceShop.Admin.Extensions;

public static class UploadsStaticFilesExtensions
{
    public static void UseSharedUploads(this WebApplication app)
    {
        var configured = app.Configuration["Uploads:RootPath"];
        var uploadsRoot = string.IsNullOrWhiteSpace(configured)
            ? Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "uploads"))
            : Path.GetFullPath(configured);

        Directory.CreateDirectory(uploadsRoot);

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(uploadsRoot),
            RequestPath = "/uploads"
        });
    }
}
