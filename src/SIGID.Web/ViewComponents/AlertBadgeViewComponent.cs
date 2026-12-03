using Microsoft.AspNetCore.Mvc;
using SIGID.Application.DTOs.Inventory;
using SIGID.Application.Interfaces.Services;

namespace SIGID.Web.ViewComponents;

/// <summary>
/// Insignia con el total de productos activos con alerta junto a «Alertas» en el menú (corrección 03).
/// Usa el servicio de alertas de la HU-23: cuenta agotados, existencias bajas y próximos al mínimo, cada producto una vez.
/// </summary>
public class AlertBadgeViewComponent : ViewComponent
{
    private const string CountKey = "SIGID.AlertCount";

    private readonly IInventoryAlertService _alertService;

    public AlertBadgeViewComponent(IInventoryAlertService alertService)
    {
        _alertService = alertService;
    }

    /// <summary>
    /// Las pantallas que ya calcularon las alertas guardan el total para no consultarlo otra vez en la misma solicitud.
    /// </summary>
    public static void Remember(HttpContext context, int totalAlerts) => context.Items[CountKey] = totalAlerts;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (User.Identity?.IsAuthenticated != true)
            return Content(string.Empty);

        if (HttpContext.Items.TryGetValue(CountKey, out var known) && known is int remembered)
            return View(remembered);

        try
        {
            var result = await _alertService.GetAlertsAsync(new InventoryAlertFilterDto(), HttpContext.RequestAborted);
            return View(result.IsSuccessful ? result.Summary.TotalAlerts : 0);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Si la consulta falla, el menú se muestra sin el contador: no se bloquea la navegación.
            return Content(string.Empty);
        }
    }
}
