using BuildingBlocks.Web;
using BuildingBlocks.Web.Errors;
using Organization.Api.Endpoints;
using Organization.Api.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ITenantRepository, InMemoryTenantRepository>();
builder.Services.AddSingleton<IGsaRepository, InMemoryGsaRepository>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.MapOpenApi();
app.MapScalarApiReference();
app.MapOrganizationEndpoints();

app.Run();
