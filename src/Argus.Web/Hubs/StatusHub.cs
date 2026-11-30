using Argus.Web.Data;
using Argus.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Argus.Web.Hubs;

/// <summary>
/// Pushes health changes to every open Argus page (§4.2). Only the server sends (through IStatusBoardNotifier),
/// so the hub has no methods for the browser to call.
/// </summary>
[Authorize] // the global AuthorizeFilter only covers MVC controllers, not hubs
public class StatusHub(IClientAppService clientApps) : Hub
{
    public const string AdminsGroup = "admins";

    public static string GroupFor(string clientId) => $"client:{clientId}";

    /// <summary>
    /// AA-69: an Operator joins one group per client app they may see, an Admin joins "admins",
    /// so a change of one client only reaches the people allowed to see that client.
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        // shortcut: groups are fixed for the connection; a changed assignment applies from the next page load, which reconnects.
        if (Context.User!.IsInRole(ArgusRoles.Admin))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminsGroup);
        }
        else
        {
            foreach (var client in await clientApps.GetVisibleAsync(Context.User!))
                await Groups.AddToGroupAsync(Context.ConnectionId, GroupFor(client.ClientId));
        }
        await base.OnConnectedAsync();
    }
}