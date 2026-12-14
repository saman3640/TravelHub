using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Security;

public static class SecurityServiceCollectionExtensions
{
    /// <summary>
    /// One call for every service: reads the token with the shared key, and registers
    /// one policy per permission. The policy name is the permission name.
    /// </summary>
    public static IServiceCollection AddTravelHubSecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();

        var settings = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwt =>
            {
                // Keep "sub" and "permission" as they are; do not rewrite them to
                // the long WS-Federation claim names.
                jwt.MapInboundClaims = false;
                jwt.TokenValidationParameters = settings.CreateValidationParameters();
            });

        var authorization = services.AddAuthorizationBuilder();

        foreach (var permission in Permissions.All)
        {
            authorization.AddPolicy(
                permission,
                policy => policy
                    .RequireAuthenticatedUser()
                    .RequireClaim(TravelHubClaims.Permission, permission));
        }

        return services;
    }
}
