using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.Primitives;
using BuildingBlocks.Domain.ValueObjects;
using TravelHub.Reservation.Domain.Entities;
using TravelHub.Reservation.Domain.Enums;
using TravelHub.Reservation.Domain.Events;
using TravelHub.Reservation.Domain.Ids;

namespace TravelHub.Reservation.Domain.Aggregates;

/// <summary>
/// A booking request. Price and items are frozen once the reservation leaves Pending:
/// a change needs a cancellation and a new reservation.
/// </summary>
public sealed class Reservation : AggregateRoot<ReservationId>
{
    private readonly List<ReservationItem> _items = [];

    private Reservation()
    {
    }

    private Reservation(ReservationId id, Guid tenantId, string code, string customerEmail)
        : base(id)
    {
        TenantId = tenantId;
        Code = code;
        CustomerEmail = customerEmail;
        Status = ReservationStatus.Pending;
    }

    /// <summary>Id of the owning tenant. Cross-context reference: this service stores only the id.</summary>
    public Guid TenantId { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string CustomerEmail { get; private set; } = string.Empty;

    public ReservationStatus Status { get; private set; }

    public Money TotalPrice { get; private set; } = null!;

    public string? ProviderReference { get; private set; }

    public string? FailureReason { get; private set; }

    public IReadOnlyCollection<ReservationItem> Items => _items.AsReadOnly();

    public static Reservation Request(
        Guid tenantId,
        string? code,
        string? customerEmail,
        IEnumerable<ReservationItem> items,
        TimeProvider clock)
    {
        if (tenantId == Guid.Empty)
        {
            throw DomainException.Create("reservation.tenant_required", "A reservation needs a tenant.");
        }

        var normalizedCode = code?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedCode) || normalizedCode.Length > 32)
        {
            throw DomainException.Create("reservation.code_required", "A reservation needs a code (max 32 characters).");
        }

        var normalizedEmail = customerEmail?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(normalizedEmail)
            || normalizedEmail.Length > 256
            || normalizedEmail.IndexOf('@', StringComparison.Ordinal) <= 0)
        {
            throw DomainException.Create("reservation.customer_email_invalid", "A valid customer e-mail is required.");
        }

        var itemList = items?.ToList() ?? [];

        if (itemList.Count == 0)
        {
            throw DomainException.Create(
                "reservation.items_required",
                "A reservation needs at least one item.");
        }

        // All items must use the same currency; Add would throw money.currency_mismatch otherwise.
        var total = itemList
            .Select(item => item.Price)
            .Aggregate(Money.Zero(itemList[0].Price.Currency), (sum, price) => sum.Add(price));

        var reservation = new Reservation(ReservationId.New(), tenantId, normalizedCode, normalizedEmail)
        {
            TotalPrice = total,
        };

        reservation._items.AddRange(itemList);
        reservation.RaiseDomainEvent(
            new ReservationRequested(reservation.Id, tenantId, normalizedCode, total, clock.GetUtcNow()));

        return reservation;
    }

    public void MarkConfirmed(string? providerReference, TimeProvider clock)
    {
        EnsurePending("confirm");

        var normalizedReference = providerReference?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedReference) || normalizedReference.Length > 64)
        {
            throw DomainException.Create(
                "reservation.provider_reference_required",
                "A provider reference is required to confirm a reservation.");
        }

        Status = ReservationStatus.Confirmed;
        ProviderReference = normalizedReference;
        RaiseDomainEvent(
            new ReservationConfirmed(Id, TenantId, normalizedReference, clock.GetUtcNow()));
    }

    public void MarkFailed(string? reason, TimeProvider clock)
    {
        EnsurePending("fail");

        Status = ReservationStatus.Failed;
        FailureReason = RequireReason(reason);
        RaiseDomainEvent(new ReservationFailed(Id, TenantId, FailureReason, clock.GetUtcNow()));
    }

    public void Cancel(string? reason, TimeProvider clock)
    {
        EnsurePending("cancel");

        Status = ReservationStatus.Cancelled;
        FailureReason = RequireReason(reason);
        RaiseDomainEvent(new ReservationCancelled(Id, TenantId, FailureReason, clock.GetUtcNow()));
    }

    private void EnsurePending(string operation)
    {
        if (Status != ReservationStatus.Pending)
        {
            throw DomainException.Create(
                "reservation.invalid_transition",
                $"Cannot {operation} a reservation in status {Status}.");
        }
    }

    private static string RequireReason(string? reason)
    {
        var normalized = reason?.Trim();

        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length > 512)
        {
            throw DomainException.Create("reservation.reason_required", "A reason is required.");
        }

        return normalized;
    }
}
