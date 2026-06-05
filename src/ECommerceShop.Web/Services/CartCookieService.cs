namespace ECommerceShop.Web.Services;

public class CartCookieService
{
    public const string CookieName = "ecomm_cart_id";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public CartCookieService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? GetCartId()
    {
        var context = _httpContextAccessor.HttpContext;
        if (context is null)
        {
            return null;
        }

        if (context.Request.Cookies.TryGetValue(CookieName, out var value) && Guid.TryParse(value, out var cartId))
        {
            return cartId;
        }

        return null;
    }

    public void SetCartId(Guid cartId)
    {
        var context = _httpContextAccessor.HttpContext;
        context?.Response.Cookies.Append(CookieName, cartId.ToString(), new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(30)
        });
    }
}
