using BuildingBlocks.Web;
using BuildingBlocks.Web.Errors;
using Scalar.AspNetCore;
using Wallet.Api;
using Wallet.Api.Endpoints;
using Wallet.Application;
using Wallet.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddWalletPersistence(builder.Configuration);
builder.Services.AddWalletApplication();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.MapOpenApi();
app.MapScalarApiReference();
app.MapWalletEndpoints();

app.Run();
