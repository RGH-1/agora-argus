using Argus.Web.Models.Dashboard;
using Argus.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Argus.Web.Controllers;

public class DashboardController(IClientAppService clientAppService, IMetricService metricService) : Controller
{
    /// <summary>The time range selector's options; the dashboard shows the range up to now.</summary>
    public static readonly IReadOnlyDictionary<string, TimeSpan> Ranges = new Dictionary<string, TimeSpan>
    {
        ["hour"] = TimeSpan.FromHours(1),
        ["day"] = TimeSpan.FromDays(1),
        ["week"] = TimeSpan.FromDays(7),
    };

    /// <summary>The charts of one client (§4.3): the one chosen in the client switcher, or ?clientId=.</summary>
    public async Task<IActionResult> Index(string? clientId, string range = "day", CancellationToken cancellationToken = default)
    {
        if (!Ranges.TryGetValue(range, out var length)) return BadRequest();

        var clients = await clientAppService.GetVisibleAsync(User, cancellationToken);
        var client = ClientSelection.Resolve(HttpContext, clients, clientId);
        if (client is null) return clientId is null ? RedirectToAction("Index", "Home") : NotFound(); // no client of their own yet: the board says why

        var toUtc = DateTime.UtcNow;
        return View(new DashboardViewModel
        {
            Client = client,
            Range = range,
            Charts = await metricService.GetDashboardAsync(client.Id, toUtc - length, toUtc, cancellationToken),
        });
    }
}