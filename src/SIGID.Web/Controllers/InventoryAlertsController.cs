using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGID.Application.DTOs.Inventory;
using SIGID.Application.Interfaces.Services;
using SIGID.Web.ViewComponents;
using SIGID.Web.ViewModels;

namespace SIGID.Web.Controllers;

/// <summary>
/// Consulta de alertas de productos agotados o con existencias bajas (HU-23).
/// Las alertas las calcula IInventoryAlertService; aquí solo se reciben los filtros.
/// </summary>
[Authorize]
public class InventoryAlertsController : Controller
{
    private readonly IInventoryAlertService _alertService;

    public InventoryAlertsController(IInventoryAlertService alertService)
    {
        _alertService = alertService;
    }

    // GET: /InventoryAlerts?q=arroz&type=OutOfStock&includeInactive=true
    public async Task<IActionResult> Index(string? q, InventoryAlertType? type, bool includeInactive, CancellationToken cancellationToken)
    {
        var model = new InventoryAlertsViewModel
        {
            SearchTerm = q?.Trim(),
            Type = type,
            IncludeInactive = includeInactive
        };

        if (!ModelState.IsValid)
        {
            model.Type = null;
            model.ErrorMessage = "Revisa los filtros: el tipo de alerta seleccionado no es válido.";
        }

        model.Result = await _alertService.GetAlertsAsync(new InventoryAlertFilterDto
        {
            SearchTerm = model.SearchTerm,
            AlertType = model.Type,
            IncludeInactive = includeInactive
        }, cancellationToken);

        if (!model.Result.IsSuccessful)
            model.ErrorMessage = model.Result.ErrorMessage;
        else if (string.IsNullOrEmpty(model.SearchTerm))
            AlertBadgeViewComponent.Remember(HttpContext, model.Result.Summary.TotalAlerts);

        return View(model);
    }
}
