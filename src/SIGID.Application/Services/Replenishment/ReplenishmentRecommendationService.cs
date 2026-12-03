using SIGID.Domain.Enums;
using SIGID.Application.Configuration;
using SIGID.Application.DTOs.Demand;
using SIGID.Application.DTOs.Inventory;
using SIGID.Application.DTOs.Replenishment;
using SIGID.Application.Interfaces.Repositories;
using SIGID.Application.Interfaces.Services;
using SIGID.Application.Services.Inventory;
using SIGID.Application.Services.Products;

namespace SIGID.Application.Services.Replenishment;

/// <summary>
/// Coordina existencias, nivel mínimo, alertas y predicción para sugerir cantidades de reposición (HU-24).
/// La demanda la calcula IDemandForecastService (SSA de la EP-05); aquí no se entrena ningún modelo propio.
/// </summary>
public class ReplenishmentRecommendationService : IReplenishmentRecommendationService
{
    public const string ProductErrorMessage = "No pudimos calcular la recomendación de este producto. Inténtalo de nuevo en unos minutos.";

    private readonly IProductRepository _productRepository;
    private readonly IInventoryAlertService _alertService;
    private readonly IDemandForecastService _forecastService;
    private readonly IDemandForecastEvaluationService _evaluationService;
    private readonly DemandForecastOptions _options;
    private readonly TimeProvider _timeProvider;

    public ReplenishmentRecommendationService(
        IProductRepository productRepository,
        IInventoryAlertService alertService,
        IDemandForecastService forecastService,
        IDemandForecastEvaluationService evaluationService,
        DemandForecastOptions options,
        TimeProvider timeProvider)
    {
        _productRepository = productRepository;
        _alertService = alertService;
        _forecastService = forecastService;
        _evaluationService = evaluationService;
        _options = options;
        _timeProvider = timeProvider;
    }

    public async Task<ReplenishmentRecommendationResultDto> GetRecommendationAsync(ReplenishmentRecommendationRequestDto request, CancellationToken cancellationToken = default)
    {
        var horizon = request.ForecastHorizon ?? _options.DefaultHorizonDays;
        var result = NewResult(request.DataSource, horizon);

        if (request.ProductId is null or <= 0)
            return Fail(result, "Selecciona un producto para calcular su recomendación.");

        var error = ValidateParameters(request.DataSource, horizon);
        if (error is not null)
            return Fail(result, error);

        ProductStockLevelDto? level;
        try
        {
            level = await _productRepository.GetStockLevelAsync(request.ProductId.Value, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Fail(result, "No pudimos consultar el producto en este momento. Inténtalo de nuevo en unos minutos.");
        }

        if (level is null)
            return Fail(result, "El producto seleccionado no existe. Elige otro producto de la lista.");

        ReplenishmentRecommendationDto recommendation;
        try
        {
            recommendation = await BuildAsync(level, request.DataSource, horizon, null, request.IncludeEvaluation, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            recommendation = Unavailable(level, request.DataSource, horizon, ProductErrorMessage);
        }

        return Complete(result, new[] { recommendation }, onlyPositive: false);
    }

    public async Task<ReplenishmentRecommendationResultDto> GetRecommendationsAsync(ReplenishmentListRequestDto request, CancellationToken cancellationToken = default)
    {
        var horizon = request.ForecastHorizon ?? _options.DefaultHorizonDays;
        var result = NewResult(request.DataSource, horizon);

        var error = ValidateParameters(request.DataSource, horizon);
        if (error is not null)
            return Fail(result, error);

        IReadOnlyList<ProductStockLevelDto> levels;
        try
        {
            // Recomendaciones operativas: solo productos activos.
            levels = await _productRepository.GetStockLevelsAsync(includeInactive: false, null, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Fail(result, "No pudimos consultar los productos en este momento. Inténtalo de nuevo en unos minutos.");
        }

        var selected = levels
            .Where(l => request.ProductIds is null || request.ProductIds.Contains(l.ProductId))
            .GroupBy(l => l.ProductId).Select(g => g.First())
            .ToList();

        var recommendations = new List<ReplenishmentRecommendationDto>();
        foreach (var level in selected)
        {
            // Si un producto falla, se informa en su fila y se siguen calculando los demás.
            try
            {
                var known = request.KnownForecasts is not null && request.KnownForecasts.TryGetValue(level.ProductId, out var f) ? f : null;
                recommendations.Add(await BuildAsync(level, request.DataSource, horizon, known, includeEvaluation: false, cancellationToken));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                recommendations.Add(Unavailable(level, request.DataSource, horizon, ProductErrorMessage));
            }
        }

        // Consulta general (corrección 04B): solo recomendaciones con cantidad positiva; las demás se cuentan aparte.
        return Complete(result, recommendations, onlyPositive: true);
    }

    private async Task<ReplenishmentRecommendationDto> BuildAsync(
        ProductStockLevelDto level, SalesDataSource dataSource, int horizon,
        DemandForecastResultDto? knownForecast, bool includeEvaluation, CancellationToken cancellationToken)
    {
        var recommendation = NewRecommendation(level, dataSource, horizon);
        var wholeUnits = !UnitOfMeasureRules.AllowsFractions(level.UnitOfMeasure);

        if (!level.IsActive)
            return NotAvailable(recommendation, "Este producto está inactivo. Actívalo para incluirlo en las recomendaciones de reposición.");

        if (recommendation.StockStatus == StockStatus.InvalidData)
            return NotAvailable(recommendation, "Las existencias o el nivel mínimo de este producto no son válidos. Revisa su configuración.");

        // Se reutiliza la predicción de la EP-05 con el mismo producto, origen y horizonte.
        var forecast = knownForecast ?? await _forecastService.ForecastAsync(new DemandForecastRequestDto
        {
            ProductId = level.ProductId,
            DataSource = dataSource,
            TrainingPeriod = TrainingPeriod.Last12Months,
            ForecastHorizon = horizon
        }, cancellationToken);

        var forecastError = ValidateForecast(forecast, level.ProductId, dataSource, horizon);
        var availability = forecast.Availability;
        recommendation.AvailabilityStatus = availability?.Status;
        recommendation.HistoricalStartDate = forecast.HistoricalStartDate;
        recommendation.HistoricalEndDate = forecast.HistoricalEndDate;

        if (forecastError is null)
        {
            recommendation.ForecastAvailable = true;
            recommendation.EvaluationAvailable = availability?.CanEvaluate == true;
            recommendation.EstimatedDemand = forecast.TotalPredictedQuantity;
            recommendation.ForecastStartDate = forecast.ForecastStartDate;
            recommendation.ForecastEndDate = forecast.ForecastEndDate;
            recommendation.IsZeroForecast = forecast.IsZeroForecast;
        }
        else
        {
            recommendation.ForecastMessage = forecastError;
        }

        if (!level.IsMinimumStockConfigured)
            return NotAvailable(recommendation, "Configura el nivel mínimo de este producto para calcular la cantidad de reposición.");

        if (recommendation.ForecastAvailable)
        {
            var calculation = ReplenishmentCalculator.Calculate(level.CurrentStock, level.MinimumStock, forecast.TotalPredictedQuantity, wholeUnits);
            if (!calculation.IsValid)
                return NotAvailable(recommendation, calculation.ErrorMessage!);

            Apply(recommendation, calculation, RecommendationType.Predictive);
            recommendation.Message = calculation.RecommendedQuantity > 0
                ? $"Se sugiere reponer {calculation.RecommendedQuantity:0.##} {level.UnitOfMeasure} para cubrir la demanda estimada de los próximos {horizon} días y conservar el nivel mínimo."
                : $"Las existencias actuales cubren la demanda estimada y el nivel mínimo: no necesita reposición para los próximos {horizon} días.";

            if (includeEvaluation && recommendation.EvaluationAvailable)
                await AddEvaluationAsync(recommendation, cancellationToken);

            return recommendation;
        }

        // Sin predicción válida no se inventa demanda: solo se informa lo necesario para recuperar el mínimo.
        var minimumOnly = ReplenishmentCalculator.CalculateMinimumOnly(level.CurrentStock, level.MinimumStock, wholeUnits);
        Apply(recommendation, minimumOnly, RecommendationType.MinimumOnly);
        recommendation.Message = minimumOnly.RecommendedQuantity > 0
            ? $"Cálculo no predictivo: para recuperar el nivel mínimo faltan {minimumOnly.RecommendedQuantity:0.##} {level.UnitOfMeasure}. No incluye la demanda futura."
            : level.CurrentStock == 0
                ? "El producto está agotado, pero sin predicción y con nivel mínimo 0 no hay datos para calcular una cantidad."
                : "Cálculo no predictivo: las existencias alcanzan el nivel mínimo. No incluye la demanda futura.";
        return recommendation;
    }

    /// <summary>
    /// Comprueba que la predicción corresponda al producto, origen y horizonte pedidos y que sus valores sean válidos.
    /// Devuelve el motivo si no se puede usar, o null si es válida.
    /// </summary>
    internal string? ValidateForecast(DemandForecastResultDto forecast, int productId, SalesDataSource dataSource, int horizon)
    {
        if (!forecast.IsSuccessful)
            return string.IsNullOrWhiteSpace(forecast.ErrorMessage)
                ? "No pudimos calcular la demanda estimada. Puedes revisar el historial de ventas o consultar el nivel mínimo de existencias."
                : forecast.ErrorMessage;

        var today = _timeProvider.GetLocalNow().Date;
        var periods = forecast.ForecastPeriods;
        var valid = forecast.ProductId == productId
            && forecast.DataSource == dataSource
            && forecast.ForecastHorizon == horizon
            && periods.Count == horizon
            && periods.All(p => double.IsFinite(p.PredictedQuantity) && p.PredictedQuantity >= 0)
            && double.IsFinite(forecast.TotalPredictedQuantity) && forecast.TotalPredictedQuantity >= 0
            && forecast.ForecastStartDate >= today;

        return valid ? null : "No pudimos calcular la demanda estimada. Puedes revisar el historial de ventas o consultar el nivel mínimo de existencias.";
    }

    private async Task AddEvaluationAsync(ReplenishmentRecommendationDto recommendation, CancellationToken cancellationToken)
    {
        var evaluation = await _evaluationService.EvaluateAsync(new DemandForecastEvaluationRequestDto
        {
            ProductId = recommendation.ProductId,
            DataSource = recommendation.DataSource,
            TrainingPeriod = TrainingPeriod.Last12Months,
            EvaluationHorizon = _options.DefaultEvaluationDays
        }, cancellationToken);

        if (evaluation.IsSuccessful && evaluation.MAE.HasValue && evaluation.RMSE.HasValue)
        {
            recommendation.Metrics = new ForecastMetricsDto { MAE = evaluation.MAE.Value, RMSE = evaluation.RMSE.Value, WAPE = evaluation.WAPE };
            recommendation.EvaluationStartDate = evaluation.EvaluationStartDate;
            recommendation.EvaluationEndDate = evaluation.EvaluationEndDate;
        }
    }

    private string? ValidateParameters(SalesDataSource dataSource, int horizon)
    {
        if (!Enum.IsDefined(dataSource))
            return "Selecciona un origen de datos válido.";

        if (horizon < _options.MinHorizonDays || horizon > _options.MaxHorizonDays)
            return $"El horizonte de planificación no es válido. Elige una cantidad de días entre {_options.MinHorizonDays} y {_options.MaxHorizonDays}.";

        return null;
    }

    /// <summary>
    /// Orden: primero los que requieren reposición (agotados, existencias bajas, próximos al mínimo y sin alerta),
    /// después los que no se pudieron calcular y al final los que no necesitan reponer.
    /// </summary>
    internal static IReadOnlyList<ReplenishmentRecommendationDto> Order(IEnumerable<ReplenishmentRecommendationDto> items)
    {
        return items
            .OrderBy(r => r.RequiresReplenishment ? 0 : r.RecommendationType == RecommendationType.NotAvailable ? 1 : 2)
            .ThenBy(r => r.AlertType.HasValue ? (int)r.AlertType.Value : 4)
            .ThenBy(r => r.ProductName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(r => r.ProductId)
            .ToList();
    }

    private ReplenishmentRecommendationResultDto NewResult(SalesDataSource dataSource, int horizon) => new()
    {
        DataSource = dataSource,
        ForecastHorizon = horizon,
        CalculatedAt = _timeProvider.GetLocalNow().DateTime
    };

    private static ReplenishmentRecommendationResultDto Complete(ReplenishmentRecommendationResultDto result, IEnumerable<ReplenishmentRecommendationDto> items, bool onlyPositive)
    {
        var ordered = Order(items);
        result.TotalProducts = ordered.Count;
        result.ProductsRequiringReplenishment = ordered.Count(r => r.RequiresReplenishment);
        result.PredictiveRecommendations = ordered.Count(r => r.RequiresReplenishment && r.RecommendationType == RecommendationType.Predictive);
        result.NonPredictiveRecommendations = ordered.Count(r => r.RequiresReplenishment && r.RecommendationType == RecommendationType.MinimumOnly);
        result.ProductsWithoutForecast = ordered.Count(r => !r.ForecastAvailable);
        result.ProductsWithZeroRecommendation = ordered.Count(r => r.RecommendedQuantity == 0);
        result.NotEvaluated = ordered.Where(r => r.RecommendationType == RecommendationType.NotAvailable).ToList();
        result.ProductsNotEvaluated = result.NotEvaluated.Count;
        // Un resultado no disponible nunca se presenta como cero ni como recomendación positiva.
        result.Recommendations = onlyPositive ? ordered.Where(r => r.RequiresReplenishment).ToList() : ordered;
        result.IsSuccessful = true;
        return result;
    }

    private static ReplenishmentRecommendationResultDto Fail(ReplenishmentRecommendationResultDto result, string message)
    {
        result.IsSuccessful = false;
        result.ErrorMessage = message;
        return result;
    }

    private ReplenishmentRecommendationDto NewRecommendation(ProductStockLevelDto level, SalesDataSource dataSource, int horizon) => new()
    {
        ProductId = level.ProductId,
        SKU = level.SKU,
        ProductName = level.ProductName,
        CurrentStock = level.CurrentStock,
        MinimumStock = level.MinimumStock,
        IsMinimumStockConfigured = level.IsMinimumStockConfigured,
        IsActive = level.IsActive,
        UnitOfMeasure = level.UnitOfMeasure,
        ForecastHorizon = horizon,
        DataSource = dataSource,
        StockStatus = StockLevelRules.Classify(level),
        AlertType = _alertService.ToAlert(level)?.AlertType
    };

    private ReplenishmentRecommendationDto Unavailable(ProductStockLevelDto level, SalesDataSource dataSource, int horizon, string message)
        => NotAvailable(NewRecommendation(level, dataSource, horizon), message);

    private static ReplenishmentRecommendationDto NotAvailable(ReplenishmentRecommendationDto recommendation, string message)
    {
        recommendation.RecommendationType = RecommendationType.NotAvailable;
        recommendation.TargetStock = null;
        recommendation.UnroundedQuantity = null;
        recommendation.RecommendedQuantity = null;
        recommendation.Message = message;
        return recommendation;
    }

    private static void Apply(ReplenishmentRecommendationDto recommendation, ReplenishmentCalculation calculation, RecommendationType type)
    {
        recommendation.RecommendationType = type;
        recommendation.TargetStock = calculation.TargetStock;
        recommendation.UnroundedQuantity = calculation.UnroundedQuantity;
        recommendation.RecommendedQuantity = calculation.RecommendedQuantity;
    }
}
