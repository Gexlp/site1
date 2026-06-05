using Microsoft.AspNetCore.Identity;

namespace ECommerceShop.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }
}
