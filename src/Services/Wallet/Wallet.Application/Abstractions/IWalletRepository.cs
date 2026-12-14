using TravelHub.Wallet.Domain.Ids;
using WalletAggregate = TravelHub.Wallet.Domain.Aggregates.Wallet;

namespace Wallet.Application.Abstractions;

public interface IWalletRepository
{
    Task AddAsync(WalletAggregate wallet, CancellationToken cancellationToken);

    /// <summary>Throws <c>wallet.not_found</c> when the wallet does not exist.</summary>
    Task<WalletAggregate> GetByIdAsync(WalletId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<WalletAggregate>> ListAllAsync(Guid? ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Saves the aggregate. When the row changed since it was read, PostgreSQL returns
    /// zero rows for the xmin check and this throws DbUpdateConcurrencyException.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
