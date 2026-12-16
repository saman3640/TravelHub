using Microsoft.EntityFrameworkCore;
using BuildingBlocks.Observability;
using BuildingBlocks.Messaging;
using BuildingBlocks.Persistence;
using BuildingBlocks.Security;
using BuildingBlocks.ServiceDiscovery;
using BuildingBlocks.Storage;
using MassTransit;
using BuildingBlocks.Web;
using BuildingBlocks.Web.Errors;
using BuildingBlocks.Web.Health;
using Reservation.Api.Endpoints;
using Reservation.Api.Documents;
using Reservation.Api.Messaging;
using Reservation.Api.Sagas;
using Reservation.Api.Realtime;
using Reservation.Application.Abstractions;
using Reservation.Application;
using Reservation.Infrastructure;
using Reservation.Infrastructure.Search;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddTravelHubObservability("reservation");

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddReservationPersistence(builder.Configuration);
builder.Services.AddReservationApplication();
builder.Services.AddReservationSearch(builder.Configuration);
builder.Services.AddTravelHubSecurity(builder.Configuration);
builder.Services.AddSignalR();
builder.Services.AddScoped<IReservationNotifier, SignalRReservationNotifier>();
builder.Services.AddConsulRegistration(builder.Configuration, "reservation");
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck<ReservationDbContext>>("database");
builder.Services.AddOpenApi();
builder.Services.AddTravelHubDocumentStorage(builder.Configuration);
builder.Services.AddTravelHubMessaging(builder.Configuration, bus =>
{
    bus.AddConsumer<PaymentCompletedConsumer>();
    bus.AddConsumer<ReservationSagaOutcomeConsumer>();
    bus.AddSagaStateMachine<ReservationSaga, ReservationSagaState>().InMemoryRepository();
});

var app = builder.Build();

// Apply EF Core migrations once when the container starts (Compose sets Database:MigrateOnStartup=true).
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ReservationDbContext>().Database.MigrateAsync();
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.UseWebSockets();
app.MapTravelHubHealthChecks();
app.MapOpenApi();
app.MapScalarApiReference();
app.MapReservationEndpoints();
app.MapReservationDocumentEndpoints();
app.MapReservationSocketEndpoints();
app.MapHub<ReservationHub>("/hubs/reservations");

app.Run();
