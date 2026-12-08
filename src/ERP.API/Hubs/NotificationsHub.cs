using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ERP.API.Hubs;

/// <summary>Authenticated, per-user notification channel. Clients cannot select their own groups.</summary>
[Authorize]
public sealed class NotificationsHub : Hub
{
    /// <summary>Adds the authenticated connection to its server-selected per-user group.</summary>
    /// <returns>The asynchronous connection initialization task.</returns>
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var id))
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{id:D}");
        await base.OnConnectedAsync();
    }
}
