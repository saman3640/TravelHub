using BuildingBlocks.Observability;
using BuildingBlocks.Security;
using BuildingBlocks.ServiceDiscovery;
using BuildingBlocks.Web;
using BuildingBlocks.Web.Errors;
using BuildingBlocks.Web.Health;
using Identity.Api.Authentication;
using Identity.Api.Endpoints;
using Identity.Api.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddTravelHubObservability("identity");

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddTravelHubSecurity(builder.Configuration);

builder.Services.Configure<IdentityOptions>(builder.Configuration.GetSection(IdentityOptions.SectionName));
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddSingleton<IUserDirectory, ConfigurationUserDirectory>();
builder.Services.AddSingleton<IRefreshTokenStore, InMemoryRefreshTokenStore>();

builder.Services.AddConsulRegistration(builder.Configuration, "identity");
builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapTravelHubHealthChecks();
app.MapOpenApi();
app.MapScalarApiReference();
app.MapIdentityEndpoints();

app.Run();
