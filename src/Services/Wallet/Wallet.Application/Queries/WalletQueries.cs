using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using Wallet.Application.Views;

namespace Wallet.Application.Queries;

public sealed record GetWalletQuery(Guid WalletId) : IQuery<WalletView>;

public sealed record ListWalletsQuery(
    Guid? OwnerId = null,
    int Page = 1,
    int PageSize = Paging.DefaultPageSize) : IQuery<PagedResult<WalletView>>;

public sealed record ListLedgerEntriesQuery(
    Guid WalletId,
    int Page = 1,
    int PageSize = Paging.DefaultPageSize) : IQuery<PagedResult<LedgerEntryView>>;

public sealed record GetPaymentQuery(Guid PaymentId) : IQuery<PaymentView>;

public sealed record ListPaymentsQuery(
    Guid? TenantId = null,
    int Page = 1,
    int PageSize = Paging.DefaultPageSize) : IQuery<PagedResult<PaymentView>>;
