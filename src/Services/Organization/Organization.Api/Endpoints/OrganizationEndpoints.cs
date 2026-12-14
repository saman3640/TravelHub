using BuildingBlocks.Web.Paging;
using BuildingBlocks.Web.Validation;
using Microsoft.AspNetCore.Http.HttpResults;
using Organization.Api.Contracts;
using Organization.Api.Persistence;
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

    private static Created<GsaResponse> CreateGsa(CreateGsaRequest request, IGsaRepository repository)
    {
        var gsa = Gsa.Create(request.Name, request.Code);
        repository.Add(gsa);

        return TypedResults.Created($"/api/gsas/{gsa.Id.Value}", GsaResponse.From(gsa));
    }

    private static Ok<PagedResult<GsaResponse>> ListGsas(
        IGsaRepository repository,
        int page = 1,
        int pageSize = Paging.DefaultPageSize)
    {
        var result = Paging.From(repository.ListAll().Select(GsaResponse.From), page, pageSize);

        return TypedResults.Ok(result);
    }

    private static Ok<GsaResponse> GetGsa(Guid gsaId, IGsaRepository repository) =>
        TypedResults.Ok(GsaResponse.From(repository.GetById(new GsaId(gsaId))));

    private static Ok<GsaResponse> DeactivateGsa(
        Guid gsaId,
        IGsaRepository gsas,
        ITenantRepository tenants)
    {
        var gsa = gsas.GetById(new GsaId(gsaId));

        // The count comes from the tenant store; the aggregate cannot see another aggregate.
        gsa.Deactivate(tenants.CountActive(gsa.Id));

        return TypedResults.Ok(GsaResponse.From(gsa));
    }

    private static Created<TenantResponse> CreateTenant(
        Guid gsaId,
        CreateTenantRequest request,
        IGsaRepository gsas,
        ITenantRepository tenants,
        TimeProvider clock)
    {
        var gsa = gsas.GetById(new GsaId(gsaId));

        var tenant = Tenant.Create(
            gsa.Id,
            TenantCode.Create(request.Code),
            request.Name,
            ContactInfo.Create(request.Contact.Email, request.Contact.Phone, request.Contact.Address),
            clock);

        tenants.Add(tenant);

        return TypedResults.Created($"/api/tenants/{tenant.Id.Value}", TenantResponse.From(tenant));
    }

    private static Ok<PagedResult<TenantResponse>> ListTenantsOfGsa(
        Guid gsaId,
        ITenantRepository repository,
        int page = 1,
        int pageSize = Paging.DefaultPageSize) =>
        ListTenants(repository, gsaId, null, page, pageSize);

    private static Ok<PagedResult<TenantResponse>> ListTenants(
        ITenantRepository repository,
        Guid? gsaId = null,
        string? status = null,
        int page = 1,
        int pageSize = Paging.DefaultPageSize)
    {
        var items = repository
            .ListAll(new TenantStatusFilter(gsaId, status))
            .Select(TenantResponse.From);

        return TypedResults.Ok(Paging.From(items, page, pageSize));
    }

    private static Ok<TenantResponse> GetTenant(Guid tenantId, ITenantRepository repository) =>
        TypedResults.Ok(TenantResponse.From(repository.GetById(new TenantId(tenantId))));

    private static Ok<TenantResponse> ActivateTenant(Guid tenantId, ITenantRepository repository, TimeProvider clock)
    {
        var tenant = repository.GetById(new TenantId(tenantId));
        tenant.Activate(clock);

        return TypedResults.Ok(TenantResponse.From(tenant));
    }

    private static Ok<TenantResponse> SuspendTenant(
        Guid tenantId,
        SuspendTenantRequest request,
        ITenantRepository repository,
        TimeProvider clock)
    {
        var tenant = repository.GetById(new TenantId(tenantId));
        tenant.Suspend(request.Reason, clock);

        return TypedResults.Ok(TenantResponse.From(tenant));
    }

    private static Ok<TenantResponse> ReactivateTenant(Guid tenantId, ITenantRepository repository, TimeProvider clock)
    {
        var tenant = repository.GetById(new TenantId(tenantId));
        tenant.Reactivate(clock);

        return TypedResults.Ok(TenantResponse.From(tenant));
    }

    private static Created<OrganizationUserResponse> AddUser(
        Guid tenantId,
        AddUserRequest request,
        ITenantRepository repository)
    {
        var tenant = repository.GetById(new TenantId(tenantId));
        var user = tenant.AddUser(request.Email, request.DisplayName);

        return TypedResults.Created($"/api/tenants/{tenantId}/users/{user.Id.Value}", OrganizationUserResponse.From(user));
    }
}
