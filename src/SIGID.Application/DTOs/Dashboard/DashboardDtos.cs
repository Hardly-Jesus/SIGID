using SIGID.Application.DTOs.Demand;
using SIGID.Application.DTOs.Inventory;
using SIGID.Application.DTOs.Replenishment;
using SIGID.Application.DTOs.Reports;

namespace SIGID.Application.DTOs.Dashboard;

/// <summary>
/// Período de los indicadores de ventas y movimientos (HU-25). Sin fechas: últimos 30 días.
/// </summary>
public class DashboardFilterDto
{
    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }
}

/// <summary>
/// Indicadores globales de productos (no dependen del período).
/// </summary>
public class DashboardProductIndicatorsDto
{
    public int TotalProducts { get; set; }

    public int ActiveProducts { get; set; }

    public int InactiveProducts { get; set; }
}

/// <summary>
/// Indicadores globales de inventario, con las reglas de alertas de la HU-23 (solo productos activos).
/// </summary>
public class DashboardInventoryIndicatorsDto
{
    public int OutOfStockProducts { get; set; }

    public int LowStockProducts { get; set; }

    /// <summary>
    /// Próximos al mínimo (hasta 3 unidades por encima del mínimo).
    /// </summary>
    public int NearMinimumProducts { get; set; }

    /// <summary>
    /// Activos sin alerta (existencias mayores que el mínimo + 3).
    /// </summary>
    public int NoAlertProducts { get; set; }

    public int PendingConfigurationProducts { get; set; }

    /// <summary>
    /// Existencias disponibles por unidad de medida (no se suman unidades distintas).
    /// </summary>
    public IReadOnlyList<UnitQuantityDto> AvailableStockSummary { get; set; } = Array.Empty<UnitQuantityDto>();

    /// <summary>
    /// true si todos los productos activos usan la misma unidad y la suma global tiene sentido.
    /// </summary>
    public bool HasSingleUnit => AvailableStockSummary.Count == 1;
}

/// <summary>
/// Indicadores de ventas del período (solo ventas reales registradas en el sistema).
/// SIGID no registra precios: no hay importe total.
/// </summary>
public class DashboardSalesIndicatorsDto
{
    public int TotalSales { get; set; }

    public IReadOnlyList<UnitQuantityDto> UnitsSold { get; set; } = Array.Empty<UnitQuantityDto>();

    public IReadOnlyList<TopSellingGroupDto> TopSellingProducts { get; set; } = Array.Empty<TopSellingGroupDto>();
}

/// <summary>
/// Cantidad de movimientos del período, por tipo.
/// </summary>
public class DashboardMovementIndicatorsDto
{
    public int TotalEntries { get; set; }

    public int TotalExits { get; set; }

    /// <summary>
    /// Salidas generadas por ventas (incluidas en TotalExits).
    /// </summary>
    public int ExitsFromSales { get; set; }
}

/// <summary>
/// Filtros del gráfico de demanda del dashboard (HU-27).
/// </summary>
public class DashboardForecastFilterDto
{
    public int? ProductId { get; set; }

    public SalesDataSource DataSource { get; set; } = SalesDataSource.Real;

    public int? ForecastHorizon { get; set; }

    /// <summary>
    /// Historial de entrenamiento (las mismas opciones de la predicción, sin el personalizado).
    /// </summary>
    public TrainingPeriod HistoricalPeriod { get; set; } = TrainingPeriod.Last12Months;
}

/// <summary>
/// Un punto del gráfico: un día con su cantidad. IsForecast distingue la estimación de la venta registrada.
/// </summary>
public class DashboardForecastPointDto
{
    public DateTime Period { get; set; }

    public double Quantity { get; set; }

    public bool IsForecast { get; set; }

    /// <summary>
    /// Rango estimado por SSA (solo en puntos pronosticados, si es válido).
    /// </summary>
    public double? LowerBound { get; set; }

    public double? UpperBound { get; set; }
}

/// <summary>
/// Datos del gráfico de demanda histórica y prevista de un producto.
/// </summary>
public class DashboardForecastChartDto
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string UnitOfMeasure { get; set; } = string.Empty;

    public SalesDataSource DataSource { get; set; }

    public TrainingPeriod HistoricalPeriod { get; set; }

    public int ForecastHorizon { get; set; }

    public IReadOnlyList<DashboardForecastPointDto> HistoricalPoints { get; set; } = Array.Empty<DashboardForecastPointDto>();

    public IReadOnlyList<DashboardForecastPointDto> ForecastPoints { get; set; } = Array.Empty<DashboardForecastPointDto>();

    /// <summary>
    /// Historial usado por el modelo (puede empezar después del período pedido si no había información).
    /// </summary>
    public DateTime? HistoricalStartDate { get; set; }

    public DateTime? HistoricalEndDate { get; set; }

    public DateTime? ForecastStartDate { get; set; }

    public DateTime? ForecastEndDate { get; set; }

    public double? TotalEstimatedDemand { get; set; }

    public double? AverageEstimatedDemand { get; set; }

    public bool ForecastAvailable { get; set; }

    public DemandDataStatus? AvailabilityStatus { get; set; }

    public bool EvaluationAvailable { get; set; }

    public bool IsZeroForecast { get; set; }

    /// <summary>
    /// Métricas de SSA en el último período evaluado (información complementaria, no garantía).
    /// </summary>
    public ForecastMetricsDto? Metrics { get; set; }

    public ForecastMetricsDto? BaselineMetrics { get; set; }

    public DateTime? EvaluationStartDate { get; set; }

    public DateTime? EvaluationEndDate { get; set; }

    /// <summary>
    /// Motivo por el que no hay predicción, o una limitación a tener en cuenta.
    /// </summary>
    public string? WarningMessage { get; set; }

    public bool IsTechnicalError { get; set; }
}

/// <summary>
/// Recomendación resumida para el dashboard (calculada por la HU-24, sin reglas propias).
/// </summary>
public class DashboardReplenishmentItemDto
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string UnitOfMeasure { get; set; } = string.Empty;

    public int CurrentStock { get; set; }

    public int MinimumStock { get; set; }

    public InventoryAlertType? AlertType { get; set; }

    public double? EstimatedDemand { get; set; }

    public decimal? RecommendedQuantity { get; set; }

    public int ForecastHorizon { get; set; }

    public RecommendationType RecommendationType { get; set; }

    public SalesDataSource DataSource { get; set; }

    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Sección predictiva del dashboard: gráfico, alertas y recomendaciones (HU-27).
/// Cada parte informa su propio error para que un fallo no oculte las demás.
/// </summary>
public class DashboardPredictiveSummaryDto
{
    public DashboardForecastFilterDto Filter { get; set; } = new();

    public DashboardForecastChartDto? ForecastChart { get; set; }

    /// <summary>
    /// Error de los filtros del gráfico (producto inexistente, horizonte inválido...).
    /// </summary>
    public string? ForecastFilterError { get; set; }

    public int OutOfStockCount { get; set; }

    public int LowStockCount { get; set; }

    public int NearMinimumCount { get; set; }

    public int TotalAlerts { get; set; }

    public IReadOnlyList<InventoryAlertDto> PriorityAlerts { get; set; } = Array.Empty<InventoryAlertDto>();

    public string? AlertsErrorMessage { get; set; }

    public IReadOnlyList<DashboardReplenishmentItemDto> ReplenishmentRecommendations { get; set; } = Array.Empty<DashboardReplenishmentItemDto>();

    public string? RecommendationsErrorMessage { get; set; }

    /// <summary>
    /// Productos consultados cuya reposición no se pudo evaluar (no se muestran como recomendaciones).
    /// </summary>
    public int ProductsNotEvaluated { get; set; }

    public DateTime CalculatedAt { get; set; }

    public bool IsSuccessful { get; set; }

    public string? ErrorMessage { get; set; }
}
