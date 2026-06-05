using ECommerceShop.Application.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ECommerceShop.Web.Pages;

public class IndexModel : PageModel
{
    private readonly ICatalogService _catalog;

    public IndexModel(ICatalogService catalog)
    {
        _catalog = catalog;
    }

    public IReadOnlyList<CategoryDto> Categories { get; private set; } = [];
    public IReadOnlyList<ProductListItemDto> Products { get; private set; } = [];

    [BindProperty(SupportsGet = true)]
    public Guid? CategoryId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    public Guid? SelectedCategoryId => CategoryId;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Categories = await _catalog.GetCategoriesAsync(cancellationToken);
        Products = await _catalog.GetProductsAsync(CategoryId, Search, cancellationToken);
    }
}
