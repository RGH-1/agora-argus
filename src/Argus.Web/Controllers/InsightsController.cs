using Argus.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Argus.Web.Controllers;

/// <summary>AI insights (§4.4): the client's suggestions and the "Generate insights" button.</summary>
public class InsightsController(IClientAppService clientAppService, IInsightService insightService) : Controller
{
    /// <summary>The insights of the client chosen in the client switcher, or ?clientId=.</summary>
    public async Task<IActionResult> Index(string? clientId, CancellationToken cancellationToken)
    {
        var client = ClientSelection.Resolve(HttpContext, await clientAppService.GetVisibleAsync(User, cancellationToken), clientId);
        if (client is null) return clientId is null ? RedirectToAction("Index", "Home") : NotFound(); // no client of their own yet: the board says why

        ViewData["Client"] = client;
        return View(await insightService.GetAllAsync(client.Id, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(string clientId, CancellationToken cancellationToken)
    {
        var client = await clientAppService.GetVisibleByClientIdAsync(User, clientId, cancellationToken);
        if (client is null) return NotFound();

        try
        {
            var created = await insightService.GenerateAsync(client, cancellationToken);
            TempData["Message"] = $"{created.Count} new insights, also sent to {client.Name}.";
        }
        catch (InsightsUnavailableException ex) // an AI failure is a message on the page, never an error page
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { clientId });
    }
}