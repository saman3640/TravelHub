using BuildingBlocks.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Reservation.Api.Realtime;

/// <summary>
/// One group per tenant. A tenant user joins only its own group; a platform operator
/// may join any tenant explicitly. The group is the isolation boundary, not the client.
/// </summary>
[Authorize]
public sealed class ReservationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        if (Context.User?.GetTenantId() is { } tenantId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, Group(tenantId));
        }

        await base.OnConnectedAsync();
    }

    /// <summary>Used by an operator console that watches one tenant at a time.</summary>
    public async Task SubscribeTenant(Guid tenantId)
    {
        var ownTenantId = Context.User?.GetTenantId();

        if (ownTenantId is not null && ownTenantId != tenantId)
        {
            throw new HubException("This connection may not watch another tenant.");
        }

        if (ownTenantId is null && Context.User?.IsPlatformOperator() != true)
        {
            throw new HubException("This connection may not watch a tenant.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, Group(tenantId));
    }

    public static string Group(Guid tenantId) => $"tenant:{tenantId}";
}
