using System.ComponentModel.DataAnnotations;
using ECommerceShop.Application.Cart;
using ECommerceShop.Infrastructure.Identity;
using ECommerceShop.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ECommerceShop.Web.Pages.Account;

public class LoginModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ICartService _cart;
    private readonly CartCookieService _cartCookie;

    public LoginModel(SignInManager<ApplicationUser> signInManager, ICartService cart, CartCookieService cartCookie)
    {
        _signInManager = signInManager;
        _cart = cart;
        _cartCookie = cartCookie;
    }

    [BindProperty]
    public LoginInput Input { get; set; } = new();

    public string? ErrorMessage { get; private set; }

    public class LoginInput
    {
        [Required]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Пароль")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Запомнить меня")]
        public bool RememberMe { get; set; }
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: false);
        if (!result.Succeeded)
        {
            ErrorMessage = "Неверный email или пароль.";
            return Page();
        }

        var user = await _signInManager.UserManager.FindByEmailAsync(Input.Email);
        if (user is not null)
        {
            var guestCartId = _cartCookie.GetCartId();
            if (guestCartId.HasValue)
            {
                await _cart.MergeGuestCartAsync(guestCartId.Value, user.Id, cancellationToken);
            }

            var cartResult = await _cart.GetOrCreateCartIdAsync(null, user.Id, cancellationToken);
            if (cartResult.Success)
            {
                _cartCookie.SetCartId(cartResult.Value);
            }
        }

        return RedirectToPage("/Index");
    }
}
