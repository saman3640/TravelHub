using BuildingBlocks.Security;
using BuildingBlocks.Web;
using BuildingBlocks.Web.Errors;
using Organization.Api.Endpoints;
using Organization.Application;
using Organization.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOrganizationPersistence(builder.Configuration);
builder.Services.AddOrganizationApplication();
builder.Services.AddTravelHubSecurity(builder.Configuration);
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapOpenApi();
app.MapScalarApiReference();
app.MapOrganizationEndpoints();

app.Run();
