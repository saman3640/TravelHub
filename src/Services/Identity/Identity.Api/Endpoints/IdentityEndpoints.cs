using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BuildingBlocks.Security;
using Identity.Api.Authentication;
using Identity.Api.Contracts;
using Identity.Api.Tokens;
using Microsoft.Extensions.Options;

namespace Identity.Api.Endpoints;

/// <summary>
/// An OAuth 2.0 token endpoint with three grants:
/// password (a user), refresh_token (rotation) and client_credentials (a service).
/// The endpoint only checks credentials and builds claims. Policies live in the APIs.
/// </summary>
public static class IdentityEndpoints
{
    private const string Bearer = "Bearer";
    private const string FormContentType = "application/x-www-form-urlencoded";

    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        var identity = app.MapGroup("/identity").WithTags("Identity");

        identity.MapPost("/token", IssueToken)
            .AllowAnonymous()
            .WithName("IssueToken")
            .WithSummary("Get an access token with password, refresh_token or client_credentials.");

        identity.MapGet("/me", GetCurrentIdentity)
            .RequireAuthorization()
            .WithName("GetCurrentIdentity");

        return app;
    }

    private static async Task<IResult> IssueToken(
        HttpContext httpContext,
        IUserDirectory users,
        IAccessTokenIssuer issuer,
        IRefreshTokenStore refreshTokens,
        IOptions<JwtOptions> jwtOptions,
        TimeProvider clock)
    {
        if (!httpContext.Request.HasFormContentType)
        {
            return Error("invalid_request", $"Send {FormContentType}.");
        }

        var form = await httpContext.Request.ReadFormAsync(httpContext.RequestAborted);
        var grantType = form["grant_type"].ToString();

        return grantType switch
        {
            "password" => PasswordGrant(form, users, issuer, refreshTokens, jwtOptions, clock),
            "refresh_token" => RefreshGrant(form, users, issuer, refreshTokens, jwtOptions, clock),
            "client_credentials" => ClientCredentialsGrant(form, users, issuer, jwtOptions, clock),
            _ => Error("unsupported_grant_type", "Use password, refresh_token or client_credentials."),
        };
    }

    private static IResult PasswordGrant(
        IFormCollection form,
        IUserDirectory users,
        IAccessTokenIssuer issuer,
        IRefreshTokenStore refreshTokens,
        IOptions<JwtOptions> jwtOptions,
        TimeProvider clock)
    {
        var email = form["username"].ToString();
        var password = form["password"].ToString();
        var user = string.IsNullOrWhiteSpace(email) ? null : users.FindByEmail(email);

        // One message for an unknown user and a wrong password: the caller must not
        // learn which accounts exist.
        if (user is null || !user.IsActive || !new PasswordHasher().Verify(password, user.PasswordHash))
        {
            return Error("invalid_grant", "The username or password is not correct.");
        }

        var refreshToken = refreshTokens.Create(user.Id, out _);
        var issued = issuer.Issue(ToSubject(user));

        return Token(issued, refreshToken, user.Scope, jwtOptions, clock);
    }

    private static IResult RefreshGrant(
        IFormCollection form,
        IUserDirectory users,
        IAccessTokenIssuer issuer,
        IRefreshTokenStore refreshTokens,
        IOptions<JwtOptions> jwtOptions,
        TimeProvider clock)
    {
        var token = form["refresh_token"].ToString();

        if (string.IsNullOrWhiteSpace(token) || !refreshTokens.TryConsume(token, out var userId))
        {
            return Error("invalid_grant", "The refresh token is not valid or was already used.");
        }

        var user = users.FindById(userId);

        if (user is null || !user.IsActive)
        {
            return Error("invalid_grant", "The account is not active.");
        }

        var rotated = refreshTokens.Create(user.Id, out _);
        var issued = issuer.Issue(ToSubject(user));

        return Token(issued, rotated, user.Scope, jwtOptions, clock);
    }

    private static IResult ClientCredentialsGrant(
        IFormCollection form,
        IUserDirectory users,
        IAccessTokenIssuer issuer,
        IOptions<JwtOptions> jwtOptions,
        TimeProvider clock)
    {
        var clientId = form["client_id"].ToString();
        var secret = form["client_secret"].ToString();
        var client = string.IsNullOrWhiteSpace(clientId) ? null : users.FindClient(clientId);

        if (client is null || !SecretsMatch(client.Secret, secret))
        {
            return Error("invalid_client", "The client id or secret is not correct.");
        }

        var subject = new TokenSubject(
            client.ClientId,
            client.ClientId,
            TenantId: null,
            GsaId: null,
            client.Permissions,
            client.Scope);

        return Token(issuer.Issue(subject), refreshToken: null, client.Scope, jwtOptions, clock);
    }

    private static IResult GetCurrentIdentity(ClaimsPrincipal principal) =>
        Results.Ok(new CurrentIdentityResponse(
            principal.GetSubject(),
            principal.GetName(),
            principal.GetTenantId(),
            principal.GetGsaId(),
            principal.FindFirst(TravelHubClaims.Scope)?.Value,
            principal.FindAll(TravelHubClaims.Permission).Select(claim => claim.Value).ToList()));

    private static TokenSubject ToSubject(IdentityUser user) => new(
        user.Id.ToString(),
        user.DisplayName,
        user.TenantId,
        user.GsaId,
        user.Permissions,
        user.Scope);

    private static IResult Token(
        IssuedAccessToken issued,
        string? refreshToken,
        string scope,
        IOptions<JwtOptions> jwtOptions,
        TimeProvider clock) =>
        Results.Ok(new TokenResponse(
            issued.Token,
            Bearer,
            (int)Math.Max(0, (issued.ExpiresAt - clock.GetUtcNow()).TotalSeconds),
            refreshToken,
            scope));

    private static IResult Error(string error, string description) =>
        Results.Json(new TokenErrorResponse(error, description), statusCode: StatusCodes.Status400BadRequest);

    private static bool SecretsMatch(string expected, string actual) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(actual));
}
