using BuildingBlocks.Domain.Exceptions;
using TravelHub.Wallet.Domain.Ids;
using WalletAggregate = TravelHub.Wallet.Domain.Aggregates.Wallet;

namespace Wallet.Api.Persistence;

public interface IWalletRepository
{
    void Add(WalletAggregate wallet);

    /// <summary>Throws <c>wallet.not_found</c> when the wallet does not exist.</summary>
    WalletAggregate GetById(WalletId id);

    IReadOnlyList<WalletAggregate> ListAll(Guid? ownerId);
}

public sealed class InMemoryWalletRepository : IWalletRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<WalletId, WalletAggregate> _wallets = [];

    public void Add(WalletAggregate wallet)
    {
        lock (_gate)
        {
            if (_wallets.Values.Any(existing =>
                existing.OwnerId == wallet.OwnerId
                && existing.OwnerType == wallet.OwnerType
                && existing.Currency.Equals(wallet.Currency)))
            {
                throw DomainException.Create(
                    "wallet.already_exists",
                    "This owner already has a wallet in this currency.");
            }

            _wallets.Add(wallet.Id, wallet);
        }
    }

    public WalletAggregate GetById(WalletId id)
    {
        lock (_gate)
        {
            return _wallets.TryGetValue(id, out var wallet)
                ? wallet
                : throw DomainException.Create("wallet.not_found", $"Wallet '{id}' does not exist.");
        }
    }

    public IReadOnlyList<WalletAggregate> ListAll(Guid? ownerId)
    {
        lock (_gate)
        {
            return _wallets.Values
                .Where(wallet => ownerId is null || wallet.OwnerId == ownerId)
                .OrderBy(wallet => wallet.Currency.Code, StringComparer.Ordinal)
                .ToList();
        }
    }
}
