using System.Text;
using ECommerceShop.Api.Extensions;
using ECommerceShop.Infrastructure;
using ECommerceShop.Infrastructure.Auth;
using ECommerceShop.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration).WriteTo.Console());

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/admin/login";
    options.AccessDeniedPath = "/admin/login";
});

var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
var jwtOptions = jwtSection.Get<JwtOptions>()
    ?? throw new InvalidOperationException("Jwt configuration is missing.");

if (string.IsNullOrWhiteSpace(jwtOptions.Key) || jwtOptions.Key.Length < 32)
{
    throw new InvalidOperationException("Jwt:Key must be at least 32 characters.");
}

builder.Services.Configure<JwtOptions>(jwtSection);

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = "SmartScheme";
        options.DefaultChallengeScheme = "SmartScheme";
    })
    .AddPolicyScheme("SmartScheme", "SmartScheme", options =>
    {
        options.ForwardDefaultSelector = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
                return JwtBearerDefaults.AuthenticationScheme;
            return IdentityConstants.ApplicationScheme;
        };
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

await DatabaseSeeder.SeedAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseSerilogRequestLogging();
app.UseHttpsRedirection();

// 1. Serve admin static files (wwwroot)
app.UseStaticFiles();

// 2. Serve shared uploads
app.UseSharedUploads();

// 3. Serve React SPA from client/dist
var spaPath = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "client", "dist"));
if (Directory.Exists(spaPath))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(spaPath),
        RequestPath = ""
    });
}

// 4. Reject WebSocket on _blazor to force LongPolling (dev tunnel doesn't do WebSocket reliably)
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/_blazor") && context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsync("LongPolling only");
        return;
    }
    await next();
});

// 5. Auth + antiforgery (needed for Blazor Server interactive forms)
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// 6. Map API controllers
app.MapControllers();

// 7. Map Blazor Admin
app.MapRazorComponents<ECommerceShop.Api.Admin.Components.App>()
    .AddInteractiveServerRenderMode();

// 7. SPA fallback — если ни один endpoint не подошёл, отдаём index.html для React Router
app.MapFallbackToFile("index.html", new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(spaPath)
});

app.Run();
