using Argus.Web.Data;
using Argus.Web.Models.Operators;
using Argus.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Argus.Web.Controllers;

/// <summary>Admin only (§4): an Operator who opens this page gets "access denied".</summary>
[Authorize(Roles = ArgusRoles.Admin)]
public class OperatorsController(IOperatorService operatorService, IClientAppService clientAppService) : Controller
{
    public async Task<IActionResult> Index() => View(await PageAsync(new NewOperatorViewModel()));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = nameof(OperatorsViewModel.NewOperator))] NewOperatorViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await operatorService.CreateOperatorAsync(model.UserName, model.Password);
            if (result.Succeeded)
            {
                TempData["Message"] = $"Operator '{model.UserName.Trim()}' created.";
                return RedirectToAction(nameof(Index));
            }
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
        }

        model.Password = string.Empty; // never send a password back to the browser
        return View(nameof(Index), await PageAsync(model));
    }

    /// <summary>Which client apps an Operator may see (AA-69). The checked boxes replace the old set.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clients(string id, int[] clientAppIds)
    {
        var account = (await operatorService.GetAllAsync()).FirstOrDefault(staff => staff.Id == id && staff.Role == ArgusRoles.Operator);
        if (account is null) return NotFound(); // only Operators: an Admin sees every client anyway

        await clientAppService.SetAssignmentsAsync(id, clientAppIds);
        TempData["Message"] = $"Client apps for '{account.UserName}' saved.";
        return RedirectToAction(nameof(Index));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        if (!await operatorService.DeleteOperatorAsync(id)) return NotFound();
        TempData["Message"] = "Operator deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<OperatorsViewModel> PageAsync(NewOperatorViewModel newOperator) => new()
    {
        Accounts = await operatorService.GetAllAsync(),
        Clients = await clientAppService.GetAllAsync(),
        Assignments = await clientAppService.GetAssignmentsAsync(),
        NewOperator = newOperator,
    };
}