using System.Net.Http.Json;
using Admin.Web.Models;
using Admin.Web.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Admin.Web.Auth;

/// <summary>
/// Server-side login endpoints. The browser posts the login form here; this handler calls
/// the Identity token endpoint through the Gateway and writes the claims into an encrypted
/// cookie. The access token never reaches JavaScript, and no token is logged.
/// </summary>
public static partial class AuthEndpoints
{
    private const string GatewayClient = "gateway";

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/login", Login).AllowAnonymous();
        app.MapPost("/auth/logout", Logout).AllowAnonymous();
        return app;
    }

    private static async Task<IResult> Login(
        HttpContext context,
        IAntiforgery antiforgery,
        IHttpClientFactory httpClientFactory,
        ILoggerFactory loggerFactory,
        IConfiguration configuration)
    {
        await antiforgery.ValidateRequestAsync(context);

        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        var username = form["username"].ToString().Trim();
        var password = form["password"].ToString();
        var returnUrl = SafeReturnUrl(form["returnUrl"].ToString());

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return TypedResults.Redirect("/login?error=missing");
        }

        var client = httpClientFactory.CreateClient(GatewayClient);

        using var body = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["username"] = username,
            ["password"] = password,
        });

        using var response = await client.PostAsync("identity/token", body, context.RequestAborted);

        if (!response.IsSuccessStatusCode)
        {
            LogLoginFailed(loggerFactory.CreateLogger("Admin.Auth"), MaskEmail(username), (int)response.StatusCode);
            return TypedResults.Redirect("/login?error=invalid");
        }

        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(context.RequestAborted);
        var parsed = JwtClaimsReader.TryRead(token?.AccessToken);

        if (token is null || parsed is null)
        {
            return TypedResults.Redirect("/login?error=invalid");
        }

        var expiresAt = parsed.ExpiresAt > DateTimeOffset.UtcNow
            ? parsed.ExpiresAt
            : DateTimeOffset.UtcNow.AddSeconds(Math.Max(30, token.ExpiresIn));

        var principal = JwtClaimsReader.CreatePrincipal(parsed, token.AccessToken, token.RefreshToken, expiresAt);
        var properties = new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8),
        };

        await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
        return TypedResults.Redirect(returnUrl);
    }

    private static async Task<IResult> Logout(HttpContext context, IAntiforgery antiforgery)
    {
        await antiforgery.ValidateRequestAsync(context);
        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return TypedResults.Redirect("/");
    }

    private static string SafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl)
        && returnUrl.StartsWith('/')
        && !returnUrl.StartsWith("//", StringComparison.Ordinal)
        && !returnUrl.StartsWith("/auth", StringComparison.OrdinalIgnoreCase)
            ? returnUrl
            : "/dashboard";

    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        return at <= 1 ? "***" : $"{email[0]}***{email[at..]}";
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Login failed for {User} with status {Status}.")]
    private static partial void LogLoginFailed(ILogger logger, string user, int status);
}
