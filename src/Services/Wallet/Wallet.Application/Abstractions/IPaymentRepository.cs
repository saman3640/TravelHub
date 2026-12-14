using TravelHub.Wallet.Domain.Ids;
using PaymentAggregate = TravelHub.Wallet.Domain.Aggregates.Payment;

namespace Wallet.Application.Abstractions;

public interface IPaymentRepository
{
    Task AddAsync(PaymentAggregate payment, CancellationToken cancellationToken);

    /// <summary>Throws <c>payment.not_found</c> when the payment does not exist.</summary>
    Task<PaymentAggregate> GetByIdAsync(PaymentId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PaymentAggregate>> ListAllAsync(Guid? tenantId, CancellationToken cancellationToken);
}
