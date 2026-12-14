using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using BuildingBlocks.Security;
using Microsoft.AspNetCore.Http.HttpResults;
using Organization.Api.Contracts;
using Organization.Application.Commands;
using Organization.Application.Queries;
using Organization.Application.Views;

namespace Organization.Api.Endpoints;

/// <summary>
/// The endpoint only translates HTTP to one message. It parses the body, sends the
/// command or query, and maps the result to a status code. No business rule lives here.
/// </summary>
public static class OrganizationEndpoints
{
    public static IEndpointRouteBuilder MapOrganizationEndpoints(this IEndpointRouteBuilder app)
    {
        // GSA and platform management stay with the platform operator.
        var gsas = app.MapGroup("/api/gsas")
            .WithTags("GSAs")
            .RequireAuthorization(Permissions.PlatformManageGsas);

        var tenants = app.MapGroup("/api/tenants")
            .WithTags("Tenants")
            .RequireAuthorization();

        gsas.MapPost("/", CreateGsa).WithName("CreateGsa");
        gsas.MapGet("/", ListGsas).WithName("ListGsas");
        gsas.MapGet("/{gsaId:guid}", GetGsa).WithName("GetGsa");
        gsas.MapPost("/{gsaId:guid}/deactivate", DeactivateGsa).WithName("DeactivateGsa");
        gsas.MapGet("/{gsaId:guid}/tenants", ListTenantsOfGsa).WithName("ListTenantsOfGsa");
        gsas.MapPost("/{gsaId:guid}/tenants", CreateTenant).WithName("CreateTenant");

        // The list is a platform view: it is not limited to one tenant.
        tenants.MapGet("/", ListTenants)
            .RequireAuthorization(Permissions.PlatformManageGsas)
            .WithName("ListTenants");

        // A route with {tenantId} also gets the isolation filter: a token for tenant A
        // cannot read tenant B, whatever the URL says.
        tenants.MapGet("/{tenantId:guid}", GetTenant)
            .RequireAuthorization(Permissions.TenantRead)
            .AddEndpointFilter<TenantIsolationFilter>()
            .WithName("GetTenant");

        tenants.MapPost("/{tenantId:guid}/activate", ActivateTenant)
            .RequireAuthorization(Permissions.PlatformManageGsas)
            .AddEndpointFilter<TenantIsolationFilter>()
            .WithName("ActivateTenant");

        tenants.MapPost("/{tenantId:guid}/suspend", SuspendTenant)
            .RequireAuthorization(Permissions.PlatformManageGsas)
            .AddEndpointFilter<TenantIsolationFilter>()
            .WithName("SuspendTenant");

        tenants.MapPost("/{tenantId:guid}/reactivate", ReactivateTenant)
            .RequireAuthorization(Permissions.PlatformManageGsas)
            .AddEndpointFilter<TenantIsolationFilter>()
            .WithName("ReactivateTenant");

        tenants.MapPost("/{tenantId:guid}/users", AddUser)
            .RequireAuthorization(Permissions.TenantManageUsers)
            .AddEndpointFilter<TenantIsolationFilter>()
            .WithName("AddTenantUser");

        return app;
    }

    private static async Task<Created<GsaView>> CreateGsa(
        CreateGsaRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var view = await sender.SendAsync(request.ToCommand(), cancellationToken);

        return TypedResults.Created($"/api/gsas/{view.Id}", view);
    }

    private static async Task<Ok<PagedResult<GsaView>>> ListGsas(
        ISender sender,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        TypedResults.Ok(await sender.SendAsync(new ListGsasQuery(page, pageSize), cancellationToken));

    private static async Task<Ok<GsaView>> GetGsa(
        Guid gsaId,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(new GetGsaQuery(gsaId), cancellationToken));

    private static async Task<Ok<GsaView>> DeactivateGsa(
        Guid gsaId,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(new DeactivateGsaCommand(gsaId), cancellationToken));

    private static Task<Ok<PagedResult<TenantView>>> ListTenantsOfGsa(
        Guid gsaId,
        ISender sender,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        ListTenants(sender, gsaId, null, page, pageSize, cancellationToken);

    private static async Task<Created<TenantView>> CreateTenant(
        Guid gsaId,
        CreateTenantRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var view = await sender.SendAsync(request.ToCommand(gsaId), cancellationToken);

        return TypedResults.Created($"/api/tenants/{view.Id}", view);
    }

    private static async Task<Ok<PagedResult<TenantView>>> ListTenants(
        ISender sender,
        Guid? gsaId = null,
        string? status = null,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        TypedResults.Ok(await sender.SendAsync(new ListTenantsQuery(gsaId, status, page, pageSize), cancellationToken));

    private static async Task<Ok<TenantView>> GetTenant(
        Guid tenantId,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(new GetTenantQuery(tenantId), cancellationToken));

    private static async Task<Ok<TenantView>> ActivateTenant(
        Guid tenantId,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(new ActivateTenantCommand(tenantId), cancellationToken));

    private static async Task<Ok<TenantView>> SuspendTenant(
        Guid tenantId,
        SuspendTenantRequest request,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(request.ToCommand(tenantId), cancellationToken));

    private static async Task<Ok<TenantView>> ReactivateTenant(
        Guid tenantId,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(new ReactivateTenantCommand(tenantId), cancellationToken));

    private static async Task<Created<OrganizationUserView>> AddUser(
        Guid tenantId,
        AddUserRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var view = await sender.SendAsync(request.ToCommand(tenantId), cancellationToken);

        return TypedResults.Created($"/api/tenants/{tenantId}/users/{view.Id}", view);
    }
}
