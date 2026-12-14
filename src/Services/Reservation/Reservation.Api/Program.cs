using BuildingBlocks.Web;
using BuildingBlocks.Web.Errors;
using Reservation.Api.Endpoints;
using Reservation.Api.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IReservationRepository, InMemoryReservationRepository>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.MapOpenApi();
app.MapScalarApiReference();
app.MapReservationEndpoints();

app.Run();
