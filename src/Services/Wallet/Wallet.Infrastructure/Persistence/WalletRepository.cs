using BuildingBlocks.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using TravelHub.Wallet.Domain.Ids;
using WalletAggregate = TravelHub.Wallet.Domain.Aggregates.Wallet;

namespace Wallet.Infrastructure.Persistence;

public interface IWalletRepository
{
    Task AddAsync(WalletAggregate wallet, CancellationToken cancellationToken);

    /// <summary>Throws <c>wallet.not_found</c> when the wallet does not exist.</summary>
    Task<WalletAggregate> GetByIdAsync(WalletId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<WalletAggregate>> ListAllAsync(Guid? ownerId, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed class WalletRepository(WalletDbContext context) : IWalletRepository
{
    public async Task AddAsync(WalletAggregate wallet, CancellationToken cancellationToken)
    {
        context.Wallets.Add(wallet);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<WalletAggregate> GetByIdAsync(WalletId id, CancellationToken cancellationToken) =>
        await context.Wallets.FirstOrDefaultAsync(wallet => wallet.Id == id, cancellationToken)
        ?? throw DomainException.Create("wallet.not_found", $"Wallet '{id}' does not exist.");

    public async Task<IReadOnlyList<WalletAggregate>> ListAllAsync(Guid? ownerId, CancellationToken cancellationToken)
    {
        var query = context.Wallets.AsNoTracking();

        if (ownerId is not null)
        {
            query = query.Where(wallet => wallet.OwnerId == ownerId);
        }

        return await query.OrderBy(wallet => wallet.Currency.Code).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Saves the aggregate. When the row changed since it was read, PostgreSQL returns
    /// zero rows for the xmin check and this throws DbUpdateConcurrencyException.
    /// </summary>
    public Task SaveChangesAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}
