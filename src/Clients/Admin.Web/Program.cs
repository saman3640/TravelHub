using Admin.Web.Auth;
using Admin.Web.Components;
using Admin.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Radzen;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "travelhub.admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

builder.Services.AddHttpClient("gateway", (services, client) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var baseUrl = (configuration["Gateway:BaseUrl"] ?? "http://localhost:18088").TrimEnd('/') + "/";
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(20);
});

builder.Services.AddScoped<GatewayApiClient>();
builder.Services.AddScoped<ReservationRealtimeService>();
builder.Services.AddRadzenComponents();
builder.Services.AddHealthChecks();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAuthentication();
app.UseAuthorization();

// Admin screens need a session. Only the public landing, login and static files are open.
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? "/";

    if (IsPublicPath(path) || context.User.Identity?.IsAuthenticated == true)
    {
        await next();
        return;
    }

    var target = $"{path}{context.Request.QueryString}";
    context.Response.Redirect($"/login?returnUrl={Uri.EscapeDataString(target)}");
});

app.UseAntiforgery();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapAuthEndpoints();
app.MapSeoEndpoints();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

static bool IsPublicPath(string path) =>
    path == "/"
    || path.StartsWith("/login", StringComparison.OrdinalIgnoreCase)
    || path.StartsWith("/auth/", StringComparison.OrdinalIgnoreCase)
    || path.StartsWith("/error", StringComparison.OrdinalIgnoreCase)
    || path.StartsWith("/not-found", StringComparison.OrdinalIgnoreCase)
    || path.StartsWith("/robots.txt", StringComparison.OrdinalIgnoreCase)
    || path.StartsWith("/sitemap.xml", StringComparison.OrdinalIgnoreCase)
    || path.StartsWith("/health", StringComparison.OrdinalIgnoreCase)
    || path.StartsWith("/favicon", StringComparison.OrdinalIgnoreCase)
    || path.StartsWith("/css/", StringComparison.OrdinalIgnoreCase)
    || path.StartsWith("/js/", StringComparison.OrdinalIgnoreCase)
    || path.StartsWith("/img/", StringComparison.OrdinalIgnoreCase)
    || path.StartsWith("/_framework/", StringComparison.OrdinalIgnoreCase)
    || path.StartsWith("/_content/", StringComparison.OrdinalIgnoreCase)
    || path.StartsWith("/_blazor", StringComparison.OrdinalIgnoreCase);

public partial class Program;
