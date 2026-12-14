using BuildingBlocks.Web.Paging;
using BuildingBlocks.Web.Validation;
using Microsoft.AspNetCore.Http.HttpResults;
using Organization.Api.Contracts;
using Organization.Infrastructure.Persistence;
using TravelHub.Organization.Domain.Aggregates;
using TravelHub.Organization.Domain.Ids;
using TravelHub.Organization.Domain.ValueObjects;

namespace Organization.Api.Endpoints;

/// <summary>
/// Endpoints are a thin translation layer: parse input, call one domain method,
/// map the result. No business rule lives here.
/// </summary>
public static class OrganizationEndpoints
{
    public static IEndpointRouteBuilder MapOrganizationEndpoints(this IEndpointRouteBuilder app)
    {
        var gsas = app.MapGroup("/api/gsas").WithTags("GSAs");
        var tenants = app.MapGroup("/api/tenants").WithTags("Tenants");

        gsas.MapPost("/", CreateGsa)
            .AddEndpointFilter<ValidationFilter<CreateGsaRequest>>()
            .WithName("CreateGsa")
            .WithSummary("Creates a General Sales Agent.");

        gsas.MapGet("/", ListGsas)
            .WithName("ListGsas")
            .WithSummary("Lists GSAs with paging.");

        gsas.MapGet("/{gsaId:guid}", GetGsa)
            .WithName("GetGsa");

        gsas.MapPost("/{gsaId:guid}/deactivate", DeactivateGsa)
            .WithName("DeactivateGsa")
            .WithSummary("Deactivates a GSA that has no active tenant.");

        gsas.MapGet("/{gsaId:guid}/tenants", ListTenantsOfGsa)
            .WithName("ListTenantsOfGsa");

        gsas.MapPost("/{gsaId:guid}/tenants", CreateTenant)
            .AddEndpointFilter<ValidationFilter<CreateTenantRequest>>()
            .WithName("CreateTenant")
            .WithSummary("Creates a tenant under a GSA.");

        tenants.MapGet("/{tenantId:guid}", GetTenant)
            .WithName("GetTenant");

        tenants.MapGet("/", ListTenants)
            .WithName("ListTenants")
            .WithSummary("Lists tenants with optional status and GSA filter.");

        tenants.MapPost("/{tenantId:guid}/activate", ActivateTenant)
            .WithName("ActivateTenant");

        tenants.MapPost("/{tenantId:guid}/suspend", SuspendTenant)
            .AddEndpointFilter<ValidationFilter<SuspendTenantRequest>>()
            .WithName("SuspendTenant");

        tenants.MapPost("/{tenantId:guid}/reactivate", ReactivateTenant)
            .WithName("ReactivateTenant");

        tenants.MapPost("/{tenantId:guid}/users", AddUser)
            .AddEndpointFilter<ValidationFilter<AddUserRequest>>()
            .WithName("AddTenantUser");

        return app;
    }

    private static async Task<Created<GsaResponse>> CreateGsa(
        CreateGsaRequest request,
        IGsaRepository repository,
        CancellationToken cancellationToken)
    {
        var gsa = Gsa.Create(request.Name, request.Code);
        await repository.AddAsync(gsa, cancellationToken);

        return TypedResults.Created($"/api/gsas/{gsa.Id.Value}", GsaResponse.From(gsa));
    }

    private static async Task<Ok<PagedResult<GsaResponse>>> ListGsas(
        IGsaRepository repository,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var gsas = await repository.ListAllAsync(cancellationToken);
        var result = Paging.From(gsas.Select(GsaResponse.From), page, pageSize);

        return TypedResults.Ok(result);
    }

    private static async Task<Ok<GsaResponse>> GetGsa(
        Guid gsaId,
        IGsaRepository repository,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(GsaResponse.From(await repository.GetByIdAsync(new GsaId(gsaId), cancellationToken)));

    private static async Task<Ok<GsaResponse>> DeactivateGsa(
        Guid gsaId,
        IGsaRepository gsas,
        ITenantRepository tenants,
        CancellationToken cancellationToken)
    {
        var gsa = await gsas.GetByIdAsync(new GsaId(gsaId), cancellationToken);

        // The count comes from the tenant store; the aggregate cannot see another aggregate.
        var activeTenantCount = await tenants.CountActiveAsync(gsa.Id, cancellationToken);
        gsa.Deactivate(activeTenantCount);

        await gsas.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(GsaResponse.From(gsa));
    }

    private static async Task<Created<TenantResponse>> CreateTenant(
        Guid gsaId,
        CreateTenantRequest request,
        IGsaRepository gsas,
        ITenantRepository tenants,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var gsa = await gsas.GetByIdAsync(new GsaId(gsaId), cancellationToken);

        var tenant = Tenant.Create(
            gsa.Id,
            TenantCode.Create(request.Code),
            request.Name,
            ContactInfo.Create(request.Contact.Email, request.Contact.Phone, request.Contact.Address),
            clock);

        await tenants.AddAsync(tenant, cancellationToken);

        return TypedResults.Created($"/api/tenants/{tenant.Id.Value}", TenantResponse.From(tenant));
    }

    private static Task<Ok<PagedResult<TenantResponse>>> ListTenantsOfGsa(
        Guid gsaId,
        ITenantRepository repository,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        ListTenants(repository, gsaId, null, page, pageSize, cancellationToken);

    private static async Task<Ok<PagedResult<TenantResponse>>> ListTenants(
        ITenantRepository repository,
        Guid? gsaId = null,
        string? status = null,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var tenants = await repository.ListAllAsync(new TenantStatusFilter(gsaId, status), cancellationToken);
        var items = tenants.Select(TenantResponse.From);

        return TypedResults.Ok(Paging.From(items, page, pageSize));
    }

    private static async Task<Ok<TenantResponse>> GetTenant(
        Guid tenantId,
        ITenantRepository repository,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(TenantResponse.From(await repository.GetByIdAsync(new TenantId(tenantId), cancellationToken)));

    private static async Task<Ok<TenantResponse>> ActivateTenant(
        Guid tenantId,
        ITenantRepository repository,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var tenant = await repository.GetByIdAsync(new TenantId(tenantId), cancellationToken);
        tenant.Activate(clock);
        await repository.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(TenantResponse.From(tenant));
    }

    private static async Task<Ok<TenantResponse>> SuspendTenant(
        Guid tenantId,
        SuspendTenantRequest request,
        ITenantRepository repository,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var tenant = await repository.GetByIdAsync(new TenantId(tenantId), cancellationToken);
        tenant.Suspend(request.Reason, clock);
        await repository.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(TenantResponse.From(tenant));
    }

    private static async Task<Ok<TenantResponse>> ReactivateTenant(
        Guid tenantId,
        ITenantRepository repository,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var tenant = await repository.GetByIdAsync(new TenantId(tenantId), cancellationToken);
        tenant.Reactivate(clock);
        await repository.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(TenantResponse.From(tenant));
    }

    private static async Task<Created<OrganizationUserResponse>> AddUser(
        Guid tenantId,
        AddUserRequest request,
        ITenantRepository repository,
        CancellationToken cancellationToken)
    {
        var tenant = await repository.GetByIdAsync(new TenantId(tenantId), cancellationToken);
        var user = tenant.AddUser(request.Email, request.DisplayName);
        await repository.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/api/tenants/{tenantId}/users/{user.Id.Value}", OrganizationUserResponse.From(user));
    }
}
