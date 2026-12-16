using Microsoft.EntityFrameworkCore;
using BuildingBlocks.Observability;
using BuildingBlocks.Messaging;
using BuildingBlocks.Persistence;
using BuildingBlocks.Security;
using BuildingBlocks.ServiceDiscovery;
using BuildingBlocks.Web;
using BuildingBlocks.Web.Errors;
using BuildingBlocks.Web.Health;
using Scalar.AspNetCore;
using Wallet.Api;
using Wallet.Api.Endpoints;
using Wallet.Api.Grpc;
using Wallet.Application;
using Wallet.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddTravelHubObservability("wallet");

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddWalletPersistence(builder.Configuration);
builder.Services.AddWalletApplication();
builder.Services.AddTravelHubSecurity(builder.Configuration);
builder.Services.AddConsulRegistration(builder.Configuration, "wallet");
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck<WalletDbContext>>("database");
builder.Services.AddOpenApi();
builder.Services.AddGrpc();
builder.Services.AddTravelHubMessaging(builder.Configuration, _ => { });

var app = builder.Build();

// Apply EF Core migrations once when the container starts (Compose sets Database:MigrateOnStartup=true).
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<WalletDbContext>().Database.MigrateAsync();
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapTravelHubHealthChecks();
app.MapOpenApi();
app.MapScalarApiReference();
app.MapWalletEndpoints();
app.MapPaymentEndpoints();
app.MapGrpcService<WalletGrpcService>();

app.Run();
