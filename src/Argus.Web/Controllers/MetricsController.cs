using System.ComponentModel.DataAnnotations;
using Argus.Web.Data.Entities;
using Argus.Web.Models.Metrics;
using Argus.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Argus.Web.Controllers;

/// <summary>The metric builder (§4.3): Admins and Operators create, edit and delete a client's charts.</summary>
public class MetricsController(IClientAppService clientAppService, IMetricService metricService) : Controller
{
    /// <summary>The charts of the client chosen in the client switcher, or ?clientId=.</summary>
    public async Task<IActionResult> Index(string? clientId, CancellationToken cancellationToken)
    {
        var client = ClientSelection.Resolve(HttpContext, await clientAppService.GetVisibleAsync(User, cancellationToken), clientId);
        if (client is null) return clientId is null ? RedirectToAction("Index", "Home") : NotFound(); // no client of their own yet: the board says why

        ViewData["Client"] = client;
        return View(await metricService.GetDefinitionsAsync(client.Id, cancellationToken));
    }

    public async Task<IActionResult> Create(string clientId, CancellationToken cancellationToken) =>
        await clientAppService.GetVisibleByClientIdAsync(User, clientId, cancellationToken) is { } client
            ? View("Edit", await FormAsync(client, null, new MetricDefinitionForm(), cancellationToken))
            : NotFound();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string clientId, [Bind(Prefix = nameof(MetricFormViewModel.Form))] MetricDefinitionForm form, CancellationToken cancellationToken)
    {
        var client = await clientAppService.GetVisibleByClientIdAsync(User, clientId, cancellationToken);
        if (client is null) return NotFound();

        if (ModelState.IsValid && await TrySaveAsync(() => metricService.CreateAsync(client.Id, form, cancellationToken)))
        {
            TempData["Message"] = $"Chart '{form.Name.Trim()}' created.";
            return RedirectToAction(nameof(Index), new { clientId });
        }
        return View("Edit", await FormAsync(client, null, form, cancellationToken));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var metric = await VisibleMetricAsync(id, cancellationToken);
        if (metric is null) return NotFound();

        var form = new MetricDefinitionForm
        {
            Name = metric.Name,
            Source = metric.Source,
            Aggregation = metric.Aggregation,
            Bucket = metric.Bucket,
            GroupBy = metric.GroupBy,
            Chart = metric.Chart,
            AlertAbove = metric.AlertAbove,
        };
        return View(await FormAsync(metric.ClientApp, metric, form, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind(Prefix = nameof(MetricFormViewModel.Form))] MetricDefinitionForm form, CancellationToken cancellationToken)
    {
        var metric = await VisibleMetricAsync(id, cancellationToken);
        if (metric is null) return NotFound();

        if (ModelState.IsValid && await TrySaveAsync(() => metricService.UpdateAsync(id, form, cancellationToken)))
        {
            TempData["Message"] = $"Chart '{form.Name.Trim()}' saved.";
            return RedirectToAction(nameof(Index), new { clientId = metric.ClientApp.ClientId });
        }
        return View(await FormAsync(metric.ClientApp, metric, form, cancellationToken));
    }

    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        await VisibleMetricAsync(id, cancellationToken) is { } metric ? View(metric) : NotFound();

    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var metric = await VisibleMetricAsync(id, cancellationToken);
        if (metric is null) return NotFound();

        await metricService.DeleteAsync(id, cancellationToken);
        TempData["Message"] = $"Chart '{metric.Name}' deleted.";
        return RedirectToAction(nameof(Index), new { clientId = metric.ClientApp.ClientId });
    }


    /// <summary>The chart, or null when it doesn't exist or belongs to a client this user may not see (AA-69).</summary>
    private async Task<MetricDefinition?> VisibleMetricAsync(int id, CancellationToken cancellationToken) =>
        await metricService.GetDefinitionAsync(id, cancellationToken) is { } metric
        && await clientAppService.GetVisibleByClientIdAsync(User, metric.ClientApp.ClientId, cancellationToken) is not null
            ? metric : null;


    /// <summary>Runs a save; the service's validation errors go next to the field they are about.</summary>
    private async Task<bool> TrySaveAsync(Func<Task> save)
    {
        try
        {
            await save();
            return true;
        }
        catch (ValidationException ex)
        {
            var field = ex.ValidationResult.MemberNames.FirstOrDefault();
            ModelState.AddModelError(field is null ? string.Empty : $"{nameof(MetricFormViewModel.Form)}.{field}", ex.ValidationResult.ErrorMessage ?? ex.Message);
            return false;
        }
    }

    private async Task<MetricFormViewModel> FormAsync(ClientApp client, MetricDefinition? metric, MetricDefinitionForm form, CancellationToken cancellationToken)
    {
        var sources = (await metricService.GetSourcesAsync(client.Id, cancellationToken)).ToList();
        // Keep a chart's current data in the list even before the client has sent any (e.g. a default chart).
        if (metric is not null && !sources.Contains(metric.Source)) sources.Insert(0, metric.Source);
        return new MetricFormViewModel { Client = client, Id = metric?.Id, Form = form, Sources = sources };
    }
}