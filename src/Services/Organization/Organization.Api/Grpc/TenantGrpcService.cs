using BuildingBlocks.Application.Messaging;
using Grpc.Core;
using Organization.Application.Queries;
using Organization.Application.Views;
using TravelHub.Grpc.Organization;

namespace Organization.Api.Grpc;

/// <summary>
/// gRPC is used for service-to-service reads: a compact contract, HTTP/2 and real
/// streaming. The rules stay in Application; this class only maps.
/// </summary>
public sealed class TenantGrpcService(ISender sender) : TenantDirectory.TenantDirectoryBase
{
    public override async Task<TenantReply> GetTenant(
        GetTenantRequest request,
        ServerCallContext context)
    {
        if (!Guid.TryParse(request.TenantId, out var tenantId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "tenant_id must be a GUID."));
        }

        var tenant = await sender.SendAsync(new GetTenantQuery(tenantId), context.CancellationToken);

        return Map(tenant);
    }

    /// <summary>
    /// Server streaming. A large directory does not need one big array in memory: each
    /// row goes out as soon as it is ready, and the client can stop at any time.
    /// </summary>
    public override async Task StreamTenants(
        StreamTenantsRequest request,
        IServerStreamWriter<TenantReply> responseStream,
        ServerCallContext context)
    {
        var gsaId = Guid.TryParse(request.GsaId, out var parsed) ? parsed : (Guid?)null;
        var pageSize = request.PageSize <= 0 ? 50 : Math.Min(request.PageSize, 200);

        var page = await sender.SendAsync(
            new ListTenantsQuery(gsaId, Status: null, Page: 1, PageSize: pageSize),
            context.CancellationToken);

        foreach (var tenant in page.Items)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            await responseStream.WriteAsync(Map(tenant));
        }
    }

    private static TenantReply Map(TenantView tenant) => new()
    {
        TenantId = tenant.Id.ToString(),
        GsaId = tenant.GsaId.ToString(),
        Code = tenant.Code,
        Name = tenant.Name,
        Status = tenant.Status,
    };
}
