using SIGID.Domain.Enums;
using SIGID.Application.DTOs.Demand;
using SIGID.Application.DTOs.Inventory;

namespace SIGID.Application.DTOs.Replenishment;

/// <summary>
/// Cómo se calculó la cantidad sugerida.
/// </summary>
public enum RecommendationType
{
    /// <summary>Con la demanda estimada por SSA: demanda del horizonte + nivel mínimo − existencias.</summary>
    Predictive = 1,

    /// <summary>Sin predicción válida: solo lo necesario para recuperar el nivel mínimo (cálculo no predictivo).</summary>
    MinimumOnly = 2,

    /// <summary>No se pudo calcular ninguna cantidad (falta el mínimo, producto inactivo, error).</summary>
    NotAvailable = 3
}

/// <summary>
/// Solicitud de recomendación para un producto (HU-24).
/// </summary>
public class ReplenishmentRecommendationRequestDto
{
    public int? ProductId { get; set; }

    public SalesDataSource DataSource { get; set; } = SalesDataSource.Real;

    /// <summary>
    /// Horizonte de planificación en días (los mismos límites que la predicción).
    /// </summary>
    public int? ForecastHorizon { get; set; }

    /// <summary>
    /// true para incluir las métricas de evaluación del modelo (HU-21), que requieren un entrenamiento adicional.
    /// </summary>
    public bool IncludeEvaluation { get; set; }
}

/// <summary>
/// Solicitud de recomendaciones para varios productos con un mismo horizonte.
/// </summary>
public class ReplenishmentListRequestDto
{
    public SalesDataSource DataSource { get; set; } = SalesDataSource.Real;

    public int? ForecastHorizon { get; set; }

    /// <summary>
    /// Productos a consultar. null = todos los productos activos.
    /// </summary>
    public IReadOnlyCollection<int>? ProductIds { get; set; }

    /// <summary>
    /// Predicciones ya calculadas en la misma solicitud (por producto), para no entrenar dos veces.
    /// </summary>
    public IReadOnlyDictionary<int, DemandForecastResultDto>? KnownForecasts { get; set; }
}

/// <summary>
/// Recomendación de reposición de un producto. Es una sugerencia de apoyo, no una orden de compra.
/// </summary>
public class ReplenishmentRecommendationDto
{
    public int ProductId { get; set; }

    public string SKU { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public int CurrentStock { get; set; }

    public int MinimumStock { get; set; }

    public bool IsMinimumStockConfigured { get; set; }

    public bool IsActive { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public int ForecastHorizon { get; set; }

    public DateTime? ForecastStartDate { get; set; }

    public DateTime? ForecastEndDate { get; set; }

    /// <summary>
    /// Historial usado por el modelo.
    /// </summary>
    public DateTime? HistoricalStartDate { get; set; }

    public DateTime? HistoricalEndDate { get; set; }

    /// <summary>
    /// Demanda total estimada del horizonte (null si no hay predicción válida).
    /// </summary>
    public double? EstimatedDemand { get; set; }

    /// <summary>
    /// Cantidad objetivo: demanda estimada + nivel mínimo (o solo el mínimo en el cálculo no predictivo).
    /// </summary>
    public decimal? TargetStock { get; set; }

    /// <summary>
    /// Diferencia entre la cantidad objetivo y las existencias, antes de redondear.
    /// </summary>
    public decimal? UnroundedQuantity { get; set; }

    /// <summary>
    /// Cantidad sugerida, nunca negativa. En unidades indivisibles se redondea hacia arriba.
    /// </summary>
    public decimal? RecommendedQuantity { get; set; }

    public InventoryAlertType? AlertType { get; set; }

    public StockStatus StockStatus { get; set; }

    public SalesDataSource DataSource { get; set; }

    public RecommendationType RecommendationType { get; set; }

    public bool ForecastAvailable { get; set; }

    /// <summary>
    /// true si el historial alcanza para evaluar la precisión del modelo (HU-21).
    /// </summary>
    public bool EvaluationAvailable { get; set; }

    public DemandDataStatus? AvailabilityStatus { get; set; }

    /// <summary>
    /// Métricas de SSA en el último período evaluado (solo si se pidieron y se pudieron calcular).
    /// </summary>
    public ForecastMetricsDto? Metrics { get; set; }

    public DateTime? EvaluationStartDate { get; set; }

    public DateTime? EvaluationEndDate { get; set; }

    /// <summary>
    /// true si la predicción estimó 0 todos los días.
    /// </summary>
    public bool IsZeroForecast { get; set; }

    /// <summary>
    /// Explicación de la recomendación o motivo por el que no se pudo calcular.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Motivo por el que no hay predicción (cuando ForecastAvailable es false).
    /// </summary>
    public string? ForecastMessage { get; set; }

    public bool RequiresReplenishment => RecommendedQuantity > 0;
}

/// <summary>
/// Resultado de una consulta de recomendaciones.
/// </summary>
public class ReplenishmentRecommendationResultDto
{
    /// <summary>
    /// En la consulta de varios productos, solo las recomendaciones con cantidad positiva.
    /// En la consulta de un producto, su resultado (aunque sea cero o no disponible).
    /// </summary>
    public IReadOnlyList<ReplenishmentRecommendationDto> Recommendations { get; set; } = Array.Empty<ReplenishmentRecommendationDto>();

    /// <summary>
    /// Productos analizados (activos consultados).
    /// </summary>
    public int TotalProducts { get; set; }

    public int ProductsRequiringReplenishment { get; set; }

    /// <summary>
    /// Recomendaciones positivas calculadas con la demanda estimada.
    /// </summary>
    public int PredictiveRecommendations { get; set; }

    /// <summary>
    /// Recomendaciones positivas no predictivas (solo recuperan el nivel mínimo).
    /// </summary>
    public int NonPredictiveRecommendations { get; set; }

    /// <summary>
    /// Productos que no se pudieron evaluar (mínimo pendiente, datos inválidos o error).
    /// </summary>
    public int ProductsNotEvaluated { get; set; }

    /// <summary>
    /// Detalle de los productos que no se pudieron evaluar, con su motivo. No son recomendaciones.
    /// </summary>
    public IReadOnlyList<ReplenishmentRecommendationDto> NotEvaluated { get; set; } = Array.Empty<ReplenishmentRecommendationDto>();

    public int ProductsWithoutForecast { get; set; }

    /// <summary>
    /// Productos cuya cantidad recomendada es 0.
    /// </summary>
    public int ProductsWithZeroRecommendation { get; set; }

    public SalesDataSource DataSource { get; set; }

    public int ForecastHorizon { get; set; }

    /// <summary>
    /// Momento en que se calcularon los resultados (las recomendaciones no se guardan).
    /// </summary>
    public DateTime CalculatedAt { get; set; }

    public bool IsSuccessful { get; set; }

    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Resultado del cálculo de la fórmula de reposición.
/// </summary>
public class ReplenishmentCalculation
{
    public bool IsValid { get; set; }

    public string? ErrorMessage { get; set; }

    public decimal TargetStock { get; set; }

    public decimal UnroundedQuantity { get; set; }

    public decimal RecommendedQuantity { get; set; }
}
