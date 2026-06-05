namespace ECommerceShop.Application.Auth;

public record RegisterRequest(string Email, string Password, string DisplayName);

public record LoginRequest(string Email, string Password);

public record AuthResponse(string Token, DateTime ExpiresAt, string Email, string? DisplayName);

public record UserProfileDto(string Id, string Email, string? DisplayName);

public record SsoRequest(string Token);
