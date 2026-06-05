namespace ECommerceShop.Infrastructure.Auth;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "ECommerceShop";
    public string Audience { get; set; } = "ECommerceShop.Client";
    public int ExpiresMinutes { get; set; } = 480;
}
