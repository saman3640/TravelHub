using BuildingBlocks.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Reservation.Application.Abstractions;
using TravelHub.Reservation.Domain.Enums;
using TravelHub.Reservation.Domain.Ids;
using ReservationAggregate = TravelHub.Reservation.Domain.Aggregates.Reservation;

namespace Reservation.Infrastructure.Persistence;

public sealed class ReservationRepository(ReservationDbContext context) : IReservationRepository
{
    public async Task AddAsync(ReservationAggregate reservation, CancellationToken cancellationToken)
    {
        context.Reservations.Add(reservation);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<ReservationAggregate> GetByIdAsync(ReservationId id, CancellationToken cancellationToken) =>
        await context.Reservations.FirstOrDefaultAsync(reservation => reservation.Id == id, cancellationToken)
        ?? throw DomainException.Create("reservation.not_found", $"Reservation '{id}' does not exist.");

    public async Task<IReadOnlyList<ReservationAggregate>> ListAllAsync(
        Guid? tenantId,
        string? status,
        CancellationToken cancellationToken)
    {
        var query = context.Reservations.AsNoTracking();

        if (tenantId is not null)
        {
            query = query.Where(reservation => reservation.TenantId == tenantId);
        }

        if (!string.IsNullOrWhiteSpace(status)
            && Enum.TryParse<ReservationStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(reservation => reservation.Status == parsedStatus);
        }

        return await query.OrderByDescending(reservation => reservation.Code).ToListAsync(cancellationToken);
    }

    public async Task<ReservationAggregate?> FindByCodeAsync(
        Guid tenantId,
        string code,
        CancellationToken cancellationToken) =>
        await context.Reservations.FirstOrDefaultAsync(
            reservation => reservation.TenantId == tenantId && reservation.Code == code,
            cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}
