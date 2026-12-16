using Microsoft.EntityFrameworkCore;
using BuildingBlocks.Observability;
using BuildingBlocks.Caching;
using BuildingBlocks.Persistence;
using BuildingBlocks.Security;
using BuildingBlocks.ServiceDiscovery;
using BuildingBlocks.Web;
using BuildingBlocks.Web.Errors;
using BuildingBlocks.Web.Health;
using Organization.Api.Endpoints;
using Organization.Api.Grpc;
using Organization.Application;
using Organization.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddTravelHubObservability("organization");

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOrganizationPersistence(builder.Configuration);
builder.Services.AddOrganizationApplication();
builder.Services.AddTravelHubSecurity(builder.Configuration);
builder.Services.AddConsulRegistration(builder.Configuration, "organization");
builder.Services.AddTravelHubCaching(builder.Configuration);
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck<OrganizationDbContext>>("database");
builder.Services.AddOpenApi();
builder.Services.AddGrpc();

var app = builder.Build();

// Apply EF Core migrations once when the container starts (Compose sets Database:MigrateOnStartup=true).
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<OrganizationDbContext>().Database.MigrateAsync();
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapTravelHubHealthChecks();
app.MapOpenApi();
app.MapScalarApiReference();
app.MapOrganizationEndpoints();
app.MapGrpcService<TenantGrpcService>();

app.Run();
