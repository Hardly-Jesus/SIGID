using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGID.Application.Configuration;
using SIGID.Application.DTOs.Dashboard;
using SIGID.Application.Interfaces.Services;
using SIGID.Web.Extensions;
using SIGID.Web.ViewComponents;
using SIGID.Web.ViewModels;

namespace SIGID.Web.Controllers;

/// <summary>
/// Dashboard con indicadores calculados a partir de los datos reales (HU-25) y la sección
/// de demanda prevista, alertas y recomendaciones (HU-27). Toda la lógica está en IDashboardService.
/// </summary>
[Authorize]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly IProductService _productService;
    private readonly DemandForecastOptions _options;

    public DashboardController(IDashboardService dashboardService, IProductService productService, DemandForecastOptions options)
    {
        _dashboardService = dashboardService;
        _productService = productService;
        _options = options;
    }

    // GET: /Dashboard?startDate=2026-11-01&endDate=2026-11-19&productId=1&dataSource=1&forecastHorizon=14
    public async Task<IActionResult> Index(DashboardFilterViewModel filter, CancellationToken cancellationToken)
    {
        // Una fecha mal escrita no impide ver el resto del dashboard.
        var invalidDates = ModelState.TryGetValue(nameof(filter.StartDate), out var s) && s.Errors.Count > 0
                        || ModelState.TryGetValue(nameof(filter.EndDate), out var e) && e.Errors.Count > 0;
        var invalidChart = !invalidDates && !ModelState.IsValid;

        var summary = await _dashboardService.GetSummaryAsync(new DashboardFilterDto
        {
            StartDate = invalidDates ? null : filter.StartDate,
            EndDate = invalidDates ? null : filter.EndDate
        }, cancellationToken);

        if (invalidDates)
            summary.PeriodErrorMessage = "Revisa las fechas del período: alguna no es válida. Se muestran los últimos 30 días.";

        filter.ForecastHorizon ??= _options.DefaultHorizonDays;

        var model = new DashboardViewModel
        {
            Summary = summary,
            Filter = filter,
            Products = await _productService.GetAllAsync(cancellationToken),
            MinHorizon = _options.MinHorizonDays,
            MaxHorizon = _options.MaxHorizonDays
        };

        // Si falla la parte predictiva, los indicadores generales se siguen mostrando.
        try
        {
            model.Predictive = await _dashboardService.GetPredictiveSummaryAsync(new DashboardForecastFilterDto
            {
                ProductId = invalidChart ? null : filter.ProductId,
                DataSource = filter.DataSource,
                ForecastHorizon = filter.ForecastHorizon,
                HistoricalPeriod = filter.HistoricalPeriod
            }, cancellationToken);

            if (invalidChart)
                model.Predictive.ForecastFilterError = "Revisa los filtros del gráfico: hay valores que no son válidos.";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            model.Predictive = new DashboardPredictiveSummaryDto
            {
                IsSuccessful = false,
                ErrorMessage = "No pudimos cargar la demanda prevista ni las recomendaciones. Los demás indicadores siguen disponibles."
            };
        }

        if (summary.AlertsErrorMessage is null)
        {
            var inventory = summary.InventoryIndicators;
            AlertBadgeViewComponent.Remember(HttpContext, inventory.OutOfStockProducts + inventory.LowStockProducts + inventory.NearMinimumProducts);
        }

        if (model.Predictive.ForecastChart is { } chart)
            model.Chart = DemandCharts.ForDashboard(chart);

        return View(model);
    }
}
