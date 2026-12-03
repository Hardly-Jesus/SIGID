using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGID.Application.Configuration;
using SIGID.Application.DTOs.Replenishment;
using SIGID.Application.Interfaces.Services;
using SIGID.Web.ViewModels;

namespace SIGID.Web.Controllers;

/// <summary>
/// Recomendaciones de reposición (HU-24). Los cálculos los hace IReplenishmentRecommendationService
/// con la predicción de la EP-05; este controlador no accede a la base de datos ni ejecuta SSA.
/// </summary>
[Authorize]
public class ReplenishmentController : Controller
{
    private readonly IReplenishmentRecommendationService _replenishmentService;
    private readonly IProductService _productService;
    private readonly DemandForecastOptions _options;

    public ReplenishmentController(IReplenishmentRecommendationService replenishmentService, IProductService productService, DemandForecastOptions options)
    {
        _replenishmentService = replenishmentService;
        _productService = productService;
        _options = options;
    }

    // GET: /Replenishment?productId=1&dataSource=1&forecastHorizon=14
    public async Task<IActionResult> Index(ReplenishmentFilterViewModel filter, CancellationToken cancellationToken)
    {
        var products = await _productService.GetActiveAsync(cancellationToken);
        var model = new ReplenishmentViewModel
        {
            Filter = filter,
            Products = products,
            MinHorizon = _options.MinHorizonDays,
            MaxHorizon = _options.MaxHorizonDays
        };

        // Primera visita: solo los filtros con el horizonte por defecto (no se calcula nada todavía).
        if (!Request.Query.Any())
        {
            filter.ForecastHorizon = _options.DefaultHorizonDays;
            ModelState.Clear();
            return View(model);
        }

        model.HasQuery = true;
        if (!ModelState.IsValid)
        {
            model.ErrorMessage = "Revisa los filtros: hay valores que no son válidos.";
            return View(model);
        }

        if (filter.ForecastHorizon is null)
        {
            model.ErrorMessage = $"Indica el horizonte de planificación, entre {_options.MinHorizonDays} y {_options.MaxHorizonDays} días.";
            return View(model);
        }

        // Un producto (con métricas de precisión) o todos los productos activos con el mismo horizonte.
        var result = filter.ProductId.HasValue
            ? await _replenishmentService.GetRecommendationAsync(new ReplenishmentRecommendationRequestDto
            {
                ProductId = filter.ProductId,
                DataSource = filter.DataSource,
                ForecastHorizon = filter.ForecastHorizon,
                IncludeEvaluation = true
            }, cancellationToken)
            : await _replenishmentService.GetRecommendationsAsync(new ReplenishmentListRequestDto
            {
                DataSource = filter.DataSource,
                ForecastHorizon = filter.ForecastHorizon
            }, cancellationToken);

        model.Result = result;
        if (!result.IsSuccessful)
        {
            model.ErrorMessage = result.ErrorMessage;
            return View(model);
        }

        // En la consulta general el servicio ya devuelve solo las cantidades positivas.
        model.Items = result.Recommendations;

        return View(model);
    }
}
