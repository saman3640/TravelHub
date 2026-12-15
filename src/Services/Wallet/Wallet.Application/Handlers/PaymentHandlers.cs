using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using BuildingBlocks.Contracts;
using BuildingBlocks.Domain.ValueObjects;
using TravelHub.Wallet.Domain.Enums;
using TravelHub.Wallet.Domain.Ids;
using Wallet.Application.Abstractions;
using Wallet.Application.Commands;
using Wallet.Application.Queries;
using Wallet.Application.Views;
using PaymentAggregate = TravelHub.Wallet.Domain.Aggregates.Payment;

namespace Wallet.Application.Handlers;

public sealed class CreatePaymentHandler(
    IPaymentRepository repository,
    IPaymentProvider provider,
    IIdempotencyStore idempotency,
    IIntegrationEventOutbox outbox,
    TimeProvider clock) : IRequestHandler<CreatePaymentCommand, PaymentView>
{
    public Task<PaymentView> HandleAsync(CreatePaymentCommand request, CancellationToken cancellationToken) =>
        IdempotentOperation.PaymentAsync(
            idempotency,
            $"payment:{request.TenantId}",
            request.IdempotencyKey,
            IdempotentOperation.Fingerprint("payment", request.TenantId, request.Amount, request.Currency),
            async () =>
            {
                var payment = PaymentAggregate.Start(
                    request.TenantId,
                    Money.Of(request.Amount, Currency.From(request.Currency)),
                    request.Provider,
                    clock,
                    request.Reference);

                var result = await provider.ChargeAsync(
                    new PaymentCharge(payment.Id.Value, payment.TenantId, request.Amount, request.Currency),
                    cancellationToken);

                payment.RecordAttempt(result.Succeeded, result.FailureReason, result.ProviderReference, clock);

                if (payment.Status == PaymentStatus.Succeeded)
                {
                    // Same SaveChanges as the payment row. The dispatcher publishes it later;
                    // a broker outage cannot lose the event.
                    await outbox.EnqueueAsync(
                        new PaymentCompletedIntegrationEvent(
                            Guid.NewGuid(),
                            payment.Id.Value,
                            payment.TenantId,
                            payment.Amount.Amount,
                            payment.Amount.Currency.Code,
                            payment.Reference,
                            payment.ProviderReference!,
                            clock.GetUtcNow()),
                        cancellationToken);
                }

                await repository.AddAsync(payment, cancellationToken);

                return PaymentView.From(payment);
            },
            cancellationToken);
}

public sealed class GetPaymentHandler(IPaymentRepository repository)
    : IRequestHandler<GetPaymentQuery, PaymentView>
{
    public async Task<PaymentView> HandleAsync(GetPaymentQuery request, CancellationToken cancellationToken) =>
        PaymentView.From(await repository.GetByIdAsync(new PaymentId(request.PaymentId), cancellationToken));
}

public sealed class ListPaymentsHandler(IPaymentRepository repository)
    : IRequestHandler<ListPaymentsQuery, PagedResult<PaymentView>>
{
    public async Task<PagedResult<PaymentView>> HandleAsync(
        ListPaymentsQuery request,
        CancellationToken cancellationToken)
    {
        var payments = await repository.ListAllAsync(request.TenantId, cancellationToken);

        return Paging.From(payments.Select(PaymentView.From), request.Page, request.PageSize);
    }
}
