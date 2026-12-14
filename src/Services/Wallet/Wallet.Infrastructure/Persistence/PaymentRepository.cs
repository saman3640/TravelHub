using BuildingBlocks.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using TravelHub.Wallet.Domain.Ids;
using Wallet.Application.Abstractions;
using PaymentAggregate = TravelHub.Wallet.Domain.Aggregates.Payment;

namespace Wallet.Infrastructure.Persistence;

public sealed class PaymentRepository(WalletDbContext context) : IPaymentRepository
{
    public async Task AddAsync(PaymentAggregate payment, CancellationToken cancellationToken)
    {
        context.Payments.Add(payment);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PaymentAggregate> GetByIdAsync(PaymentId id, CancellationToken cancellationToken) =>
        await context.Payments.FirstOrDefaultAsync(payment => payment.Id == id, cancellationToken)
        ?? throw DomainException.Create("payment.not_found", $"Payment '{id}' does not exist.");

    public async Task<IReadOnlyList<PaymentAggregate>> ListAllAsync(
        Guid? tenantId,
        CancellationToken cancellationToken)
    {
        var query = context.Payments.AsNoTracking();

        if (tenantId is not null)
        {
            query = query.Where(payment => payment.TenantId == tenantId);
        }

        return await query.OrderByDescending(payment => payment.Id).ToListAsync(cancellationToken);
    }
}
