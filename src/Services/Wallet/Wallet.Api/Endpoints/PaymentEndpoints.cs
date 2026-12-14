using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using BuildingBlocks.Security;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Wallet.Api.Contracts;
using Wallet.Application.Queries;
using Wallet.Application.Views;

namespace Wallet.Api.Endpoints;

public static class PaymentEndpoints
{
    private const string IdempotencyHeader = "Idempotency-Key";

    public static IEndpointRouteBuilder MapPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        var payments = app.MapGroup("/api/payments")
            .WithTags("Payments")
            .RequireAuthorization(Permissions.PaymentRead);

        payments.MapPost("/", Create)
            .RequireAuthorization(Permissions.PaymentCreate)
            .WithName("CreatePayment");

        payments.MapGet("/", List).WithName("ListPayments");
        payments.MapGet("/{paymentId:guid}", Get).WithName("GetPayment");

        return app;
    }

    private static async Task<Created<PaymentView>> Create(
        CreatePaymentRequest request,
        [FromHeader(Name = IdempotencyHeader)] string? idempotencyKey,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var view = await sender.SendAsync(request.ToCommand(idempotencyKey), cancellationToken);

        // The payment is final in this response: succeeded or declined in one call.
        return TypedResults.Created($"/api/payments/{view.Id}", view);
    }

    private static async Task<Ok<PagedResult<PaymentView>>> List(
        ISender sender,
        Guid? tenantId = null,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        TypedResults.Ok(await sender.SendAsync(new ListPaymentsQuery(tenantId, page, pageSize), cancellationToken));

    private static async Task<Ok<PaymentView>> Get(
        Guid paymentId,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(new GetPaymentQuery(paymentId), cancellationToken));
}
