using BuildingBlocks.Messaging;
using BuildingBlocks.Security;
using BuildingBlocks.ServiceDiscovery;
using MassTransit;
using BuildingBlocks.Web;
using BuildingBlocks.Web.Errors;
using Reservation.Api.Endpoints;
using Reservation.Api.Messaging;
using Reservation.Api.Sagas;
using Reservation.Api.Realtime;
using Reservation.Application.Abstractions;
using Reservation.Application;
using Reservation.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddReservationPersistence(builder.Configuration);
builder.Services.AddReservationApplication();
builder.Services.AddTravelHubSecurity(builder.Configuration);
builder.Services.AddSignalR();
builder.Services.AddScoped<IReservationNotifier, SignalRReservationNotifier>();
builder.Services.AddConsulRegistration(builder.Configuration, "reservation");
builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();
builder.Services.AddTravelHubMessaging(builder.Configuration, bus =>
{
    bus.AddConsumer<PaymentCompletedConsumer>();
    bus.AddConsumer<ReservationSagaOutcomeConsumer>();
    bus.AddSagaStateMachine<ReservationSaga, ReservationSagaState>().InMemoryRepository();
});

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.UseWebSockets();
app.MapHealthChecks("/health");
app.MapOpenApi();
app.MapScalarApiReference();
app.MapReservationEndpoints();
app.MapReservationSocketEndpoints();
app.MapHub<ReservationHub>("/hubs/reservations");

app.Run();
