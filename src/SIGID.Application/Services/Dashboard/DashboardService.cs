using SIGID.Application.Configuration;
using SIGID.Application.DTOs;
using SIGID.Application.DTOs.Dashboard;
using SIGID.Application.DTOs.Demand;
using SIGID.Application.DTOs.Inventory;
using SIGID.Application.DTOs.Replenishment;
using SIGID.Application.Interfaces.Repositories;
using SIGID.Application.Interfaces.Services;
using SIGID.Application.Services.Demand;
using SIGID.Application.Services.Inventory;
using SIGID.Application.Services.Products;
using SIGID.Application.Services.Reports;
using SIGID.Domain.Enums;

namespace SIGID.Application.Services.Dashboard;

/// <summary>
/// Calcula los indicadores del dashboard a partir de los datos almacenados (HU-25) y coordina
/// el gráfico de demanda, las alertas y las recomendaciones (HU-27) reutilizando sus servicios.
/// Solo consulta: no modifica productos, existencias, ventas ni movimientos.
/// </summary>
public class DashboardService : IDashboardService
{
    private const int RecentMovementsCount = 6;
    private const int AttentionListSize = 6;
    private const int TopProductsPerUnit = 3;
    private const int PriorityAlertsCount = 5;

    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ISupplierRepository _supplierRepository;
    private readonly IInventoryMovementRepository _movementRepository;
    private readonly ISaleRepository _saleRepository;
    private readonly IInventoryAlertService _alertService;
    private readonly IDemandForecastService _forecastService;
    private readonly IDemandForecastEvaluationService _evaluationService;
    private readonly IReplenishmentRecommendationService _replenishmentService;
    private readonly DemandForecastOptions _options;
    private readonly TimeProvider _timeProvider;

    public DashboardService(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository,
        ISupplierRepository supplierRepository,
        IInventoryMovementRepository movementRepository,
        ISaleRepository saleRepository,
        IInventoryAlertService alertService,
        IDemandForecastService forecastService,
        IDemandForecastEvaluationService evaluationService,
        IReplenishmentRecommendationService replenishmentService,
        DemandForecastOptions options,
        TimeProvider timeProvider)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
        _supplierRepository = supplierRepository;
        _movementRepository = movementRepository;
        _saleRepository = saleRepository;
        _alertService = alertService;
        _forecastService = forecastService;
        _evaluationService = evaluationService;
        _replenishmentService = replenishmentService;
        _options = options;
        _timeProvider = timeProvider;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(DashboardFilterDto? filter = null, CancellationToken cancellationToken = default)
    {
        filter ??= new DashboardFilterDto();
        var now = _timeProvider.GetLocalNow().DateTime;
        var summary = new DashboardSummaryDto { CalculatedAt = now };

        // ---------- Indicadores globales (no dependen del período) ----------
        var products = await _productRepository.GetAllAsync(cancellationToken);
        var categories = await _categoryRepository.GetAllAsync(cancellationToken);
        var suppliers = await _supplierRepository.GetAllAsync(cancellationToken);
        var recent = await _movementRepository.GetRecentAsync(RecentMovementsCount, cancellationToken);

        var active = products.Where(p => p.IsActive).ToList();

        summary.TotalProducts = products.Count;
        summary.ActiveProducts = active.Count;
        summary.TotalCategories = categories.Count;
        summary.TotalSuppliers = suppliers.Count;
        summary.TotalUnitsInStock = active.Sum(p => p.CurrentStock);
        summary.RecentMovements = recent.Select(InventoryService.MapToDto).ToList();
        summary.ProductIndicators = new DashboardProductIndicatorsDto
        {
            TotalProducts = products.Count,
            ActiveProducts = active.Count,
            InactiveProducts = products.Count - active.Count
        };

        // Las cantidades disponibles se agrupan por unidad de medida: no se suman UND con KG o CAJA.
        var inventory = new DashboardInventoryIndicatorsDto
        {
            AvailableStockSummary = ReportPeriodRules.ByUnit(active, p => p.UnitOfMeasure, p => p.CurrentStock)
        };

        // Agotados y existencias bajas con las mismas reglas de la HU-23 (solo productos activos).
        var alerts = await _alertService.GetAlertsAsync(new InventoryAlertFilterDto(), cancellationToken);
        if (alerts.IsSuccessful)
        {
            inventory.OutOfStockProducts = alerts.Summary.OutOfStockCount;
            inventory.LowStockProducts = alerts.Summary.LowStockCount;
            inventory.NearMinimumProducts = alerts.Summary.NearMinimumCount;
            inventory.PendingConfigurationProducts = alerts.Summary.PendingConfigurationCount;
            // Sin alerta: activos con existencias por encima del mínimo + 3 (misma regla, sin recalcular en la vista).
            inventory.NoAlertProducts = active.Count(p => p.GetStockStatus() == StockStatus.Normal);

            var byId = active.ToDictionary(p => p.Id);
            summary.ProductsNeedingAttention = alerts.Alerts
                .Where(a => byId.ContainsKey(a.ProductId))
                .Take(AttentionListSize)
                .Select(a => ProductService.MapToDto(byId[a.ProductId]))
                .ToList();
        }
        else
        {
            summary.AlertsErrorMessage = alerts.ErrorMessage;
        }

        summary.OutOfStockProducts = inventory.OutOfStockProducts;
        summary.LowStockProducts = inventory.LowStockProducts;
        summary.InventoryIndicators = inventory;

        // ---------- Indicadores del período ----------
        var (period, error) = ReportPeriodRules.Resolve(filter.StartDate, filter.EndDate, now.Date);
        if (period is null)
        {
            // Con un período inválido no se muestran cifras del período, pero sí los indicadores globales.
            summary.PeriodErrorMessage = error;
            summary.StartDate = filter.StartDate?.Date ?? now.Date;
            summary.EndDate = filter.EndDate?.Date ?? now.Date;
            return summary;
        }

        summary.StartDate = period.StartDate;
        summary.EndDate = period.EndDate;
        summary.IsDefaultPeriod = period.IsDefault;

        try
        {
            var from = period.StartDate;
            var to = ReportPeriodRules.EndExclusive(period);

            var sold = await _saleRepository.GetSoldQuantitiesByProductAsync(from, to, cancellationToken: cancellationToken);
            summary.SalesIndicators = new DashboardSalesIndicatorsDto
            {
                TotalSales = await _saleRepository.CountInPeriodAsync(from, to, cancellationToken: cancellationToken),
                UnitsSold = ReportPeriodRules.ByUnit(sold, s => s.UnitOfMeasure, s => s.Quantity),
                TopSellingProducts = ReportPeriodRules.TopSelling(sold, TopProductsPerUnit)
            };

            var counts = await _movementRepository.CountByTypeAsync(null, from, to, cancellationToken);
            summary.MovementIndicators = new DashboardMovementIndicatorsDto
            {
                TotalEntries = counts.Entries,
                TotalExits = counts.Exits,
                ExitsFromSales = counts.ExitsFromSales
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            summary.PeriodQueryErrorMessage = "No pudimos consultar las ventas y los movimientos del período. Actualiza la página o inténtalo de nuevo.";
        }

        return summary;
    }

    public async Task<DashboardPredictiveSummaryDto> GetPredictiveSummaryAsync(DashboardForecastFilterDto filter, CancellationToken cancellationToken = default)
    {
        var horizon = filter.ForecastHorizon ?? _options.DefaultHorizonDays;
        filter.ForecastHorizon = horizon;
        var result = new DashboardPredictiveSummaryDto
        {
            Filter = filter,
            CalculatedAt = _timeProvider.GetLocalNow().DateTime,
            IsSuccessful = true
        };

        var filterError = ValidateForecastFilter(filter, horizon);
        result.ForecastFilterError = filterError;

        // ---------- Alertas (HU-23) ----------
        IReadOnlyList<InventoryAlertDto> priority = Array.Empty<InventoryAlertDto>();
        try
        {
            var alerts = await _alertService.GetAlertsAsync(new InventoryAlertFilterDto(), cancellationToken);
            if (alerts.IsSuccessful)
            {
                result.OutOfStockCount = alerts.Summary.OutOfStockCount;
                result.LowStockCount = alerts.Summary.LowStockCount;
                result.NearMinimumCount = alerts.Summary.NearMinimumCount;
                result.TotalAlerts = alerts.Summary.TotalAlerts;
                priority = alerts.Alerts.Take(PriorityAlertsCount).ToList();
                result.PriorityAlerts = priority;
            }
            else
            {
                result.AlertsErrorMessage = alerts.ErrorMessage;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            result.AlertsErrorMessage = InventoryAlertService.QueryErrorMessage;
        }

        // ---------- Gráfico de demanda (HU-18/HU-19 a través de IDemandForecastService) ----------
        DemandForecastResultDto? chartForecast = null;
        if (filterError is null && filter.ProductId.HasValue)
        {
            try
            {
                chartForecast = await _forecastService.ForecastAsync(new DemandForecastRequestDto
                {
                    ProductId = filter.ProductId,
                    DataSource = filter.DataSource,
                    TrainingPeriod = filter.HistoricalPeriod,
                    ForecastHorizon = horizon
                }, cancellationToken);

                result.ForecastChart = await BuildChartAsync(chartForecast, filter, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                result.ForecastChart = new DashboardForecastChartDto
                {
                    ProductId = filter.ProductId.Value,
                    DataSource = filter.DataSource,
                    ForecastHorizon = horizon,
                    HistoricalPeriod = filter.HistoricalPeriod,
                    WarningMessage = DemandForecastService.TechnicalErrorMessage,
                    IsTechnicalError = true
                };
            }
        }

        // ---------- Recomendaciones (HU-24) para los productos prioritarios y el producto del gráfico ----------
        var ids = priority.Where(a => a.IsActive).Select(a => a.ProductId).ToList();
        if (filter.ProductId.HasValue && filterError is null && !ids.Contains(filter.ProductId.Value))
            ids.Add(filter.ProductId.Value);

        if (ids.Count > 0)
        {
            // La predicción del gráfico se reutiliza si tiene el mismo historial que usan las recomendaciones (12 meses).
            Dictionary<int, DemandForecastResultDto>? known = null;
            if (chartForecast is not null && filter.HistoricalPeriod == TrainingPeriod.Last12Months)
                known = new Dictionary<int, DemandForecastResultDto> { [chartForecast.ProductId] = chartForecast };

            try
            {
                var recommendations = await _replenishmentService.GetRecommendationsAsync(new ReplenishmentListRequestDto
                {
                    DataSource = filter.DataSource,
                    ForecastHorizon = horizon,
                    ProductIds = ids,
                    KnownForecasts = known
                }, cancellationToken);

                if (recommendations.IsSuccessful)
                {
                    result.ReplenishmentRecommendations = recommendations.Recommendations.Select(ToItem).ToList();
                    result.ProductsNotEvaluated = recommendations.ProductsNotEvaluated;
                }
                else
                    result.RecommendationsErrorMessage = recommendations.ErrorMessage;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                result.RecommendationsErrorMessage = "No pudimos calcular las recomendaciones de reposición. Los demás indicadores siguen disponibles.";
            }
        }

        return result;
    }

    private string? ValidateForecastFilter(DashboardForecastFilterDto filter, int horizon)
    {
        if (filter.ProductId is <= 0)
            return "Selecciona un producto válido para ver su demanda.";

        if (!Enum.IsDefined(filter.DataSource))
            return "Selecciona un origen de datos válido.";

        if (!Enum.IsDefined(filter.HistoricalPeriod) || filter.HistoricalPeriod == TrainingPeriod.Custom)
            return "Selecciona un historial válido.";

        if (horizon < _options.MinHorizonDays || horizon > _options.MaxHorizonDays)
            return $"El horizonte de predicción no es válido. Elige una cantidad de días entre {_options.MinHorizonDays} y {_options.MaxHorizonDays}.";

        return null;
    }

    /// <summary>
    /// Prepara las series del gráfico (TASK 27.4). Las dos series son diarias: el historial viene de la misma
    /// serie que usa el análisis histórico (DemandHistoryService) y el pronóstico, del modelo SSA.
    /// No se agregan puntos artificiales: si no hay predicción válida, la serie futura queda vacía.
    /// </summary>
    internal async Task<DashboardForecastChartDto> BuildChartAsync(DemandForecastResultDto forecast, DashboardForecastFilterDto filter, CancellationToken cancellationToken)
    {
        var chart = new DashboardForecastChartDto
        {
            ProductId = forecast.ProductId,
            ProductName = forecast.ProductName,
            UnitOfMeasure = forecast.UnitOfMeasure,
            DataSource = forecast.DataSource,
            HistoricalPeriod = filter.HistoricalPeriod,
            ForecastHorizon = forecast.ForecastHorizon,
            HistoricalStartDate = forecast.HistoricalStartDate,
            HistoricalEndDate = forecast.HistoricalEndDate,
            AvailabilityStatus = forecast.Availability?.Status,
            HistoricalPoints = forecast.HistoricalPeriods
                .Where(p => double.IsFinite(p.Quantity) && p.Quantity >= 0)
                .OrderBy(p => p.Date)
                .Select(p => new DashboardForecastPointDto { Period = p.Date, Quantity = p.Quantity })
                .ToList()
        };

        var valid = forecast.IsSuccessful
            && forecast.ForecastPeriods.Count > 0
            && forecast.ForecastPeriods.All(p => double.IsFinite(p.PredictedQuantity) && p.PredictedQuantity >= 0);

        if (!valid)
        {
            chart.WarningMessage = forecast.ErrorMessage ?? "No pudimos calcular la demanda estimada. Puedes revisar el historial de ventas o consultar el nivel mínimo de existencias.";
            chart.IsTechnicalError = forecast.IsTechnicalError;
            return chart;
        }

        var lastHistory = chart.HistoricalPoints.Count > 0 ? chart.HistoricalPoints[^1].Period : (DateTime?)null;
        chart.ForecastPoints = forecast.ForecastPeriods
            .OrderBy(p => p.Date)
            .Where(p => lastHistory is null || p.Date > lastHistory) // el futuro nunca se superpone al historial
            .Select(p => new DashboardForecastPointDto
            {
                Period = p.Date, Quantity = p.PredictedQuantity, IsForecast = true,
                LowerBound = forecast.HasPredictionBounds ? p.LowerBound : null,
                UpperBound = forecast.HasPredictionBounds ? p.UpperBound : null
            })
            .ToList();
        chart.ForecastAvailable = chart.ForecastPoints.Count > 0;
        chart.ForecastStartDate = forecast.ForecastStartDate;
        chart.ForecastEndDate = forecast.ForecastEndDate;
        chart.TotalEstimatedDemand = forecast.TotalPredictedQuantity;
        chart.AverageEstimatedDemand = forecast.AveragePredictedQuantity;
        chart.IsZeroForecast = forecast.IsZeroForecast;
        chart.EvaluationAvailable = forecast.Availability?.CanEvaluate == true;

        if (!chart.EvaluationAvailable)
        {
            chart.WarningMessage = "La predicción está disponible, pero el historial no alcanza para evaluar su precisión. Tómala con más cautela.";
            return chart;
        }

        // Métricas de la HU-21 como información complementaria. Si fallan, el gráfico se muestra igual.
        try
        {
            var evaluation = await _evaluationService.EvaluateAsync(new DemandForecastEvaluationRequestDto
            {
                ProductId = forecast.ProductId,
                DataSource = forecast.DataSource,
                TrainingPeriod = filter.HistoricalPeriod,
                EvaluationHorizon = _options.DefaultEvaluationDays
            }, cancellationToken);

            if (evaluation.IsSuccessful && evaluation.MAE.HasValue && evaluation.RMSE.HasValue)
            {
                chart.Metrics = new ForecastMetricsDto { MAE = evaluation.MAE.Value, RMSE = evaluation.RMSE.Value, WAPE = evaluation.WAPE };
                if (evaluation.BaselineMAE.HasValue && evaluation.BaselineRMSE.HasValue)
                    chart.BaselineMetrics = new ForecastMetricsDto { MAE = evaluation.BaselineMAE.Value, RMSE = evaluation.BaselineRMSE.Value, WAPE = evaluation.BaselineWAPE };
                chart.EvaluationStartDate = evaluation.EvaluationStartDate;
                chart.EvaluationEndDate = evaluation.EvaluationEndDate;
            }
            else
            {
                chart.EvaluationAvailable = false;
                chart.WarningMessage = "No pudimos evaluar la precisión del modelo para este producto. La predicción se muestra sin métricas.";
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            chart.EvaluationAvailable = false;
            chart.WarningMessage = "No pudimos evaluar la precisión del modelo para este producto. La predicción se muestra sin métricas.";
        }

        return chart;
    }

    private static DashboardReplenishmentItemDto ToItem(ReplenishmentRecommendationDto r) => new()
    {
        ProductId = r.ProductId,
        ProductName = r.ProductName,
        UnitOfMeasure = r.UnitOfMeasure,
        CurrentStock = r.CurrentStock,
        MinimumStock = r.MinimumStock,
        AlertType = r.AlertType,
        EstimatedDemand = r.EstimatedDemand,
        RecommendedQuantity = r.RecommendedQuantity,
        ForecastHorizon = r.ForecastHorizon,
        RecommendationType = r.RecommendationType,
        DataSource = r.DataSource,
        Message = r.Message
    };
}
