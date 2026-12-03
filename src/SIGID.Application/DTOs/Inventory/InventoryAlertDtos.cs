namespace SIGID.Application.DTOs.Inventory;

/// <summary>
/// Tipo de alerta de inventario (HU-23 y corrección 04A). El valor también es la prioridad: 1 es la más urgente.
/// </summary>
public enum InventoryAlertType
{
    /// <summary>Agotado (rojo).</summary>
    OutOfStock = 1,

    /// <summary>Existencias bajas (naranja).</summary>
    LowStock = 2,

    /// <summary>Próximo al mínimo (amarillo): conviene revisar la reposición.</summary>
    NearMinimum = 3
}

/// <summary>
/// Alerta activa de un producto. Se calcula al consultar con las existencias y el mínimo actuales.
/// </summary>
public class InventoryAlertDto
{
    public int ProductId { get; set; }

    public string SKU { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string? CategoryName { get; set; }

    public int CurrentStock { get; set; }

    public int MinimumStock { get; set; }

    public bool IsMinimumStockConfigured { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public InventoryAlertType AlertType { get; set; }

    /// <summary>
    /// 1 = agotado (más urgente), 2 = existencias bajas, 3 = próximo al mínimo.
    /// </summary>
    public int Priority { get; set; }

    public bool IsActive { get; set; }
}

/// <summary>
/// Filtros de la consulta de alertas.
/// </summary>
public class InventoryAlertFilterDto
{
    /// <summary>
    /// null = todas las alertas.
    /// </summary>
    public InventoryAlertType? AlertType { get; set; }

    public string? SearchTerm { get; set; }

    /// <summary>
    /// Los productos inactivos no se incluyen salvo que se pida expresamente.
    /// </summary>
    public bool IncludeInactive { get; set; }
}

/// <summary>
/// Indicadores de las alertas. Cuentan productos activos, cada uno una sola vez.
/// </summary>
public class InventoryAlertSummaryDto
{
    public int TotalAlerts { get; set; }

    public int LowStockCount { get; set; }

    public int OutOfStockCount { get; set; }

    public int NearMinimumCount { get; set; }

    /// <summary>
    /// Productos activos con existencias cuyo nivel mínimo falta configurar (no generan alerta de stock bajo).
    /// </summary>
    public int PendingConfigurationCount { get; set; }

    /// <summary>
    /// Alertas de productos inactivos (solo cuando se incluyen). No se suman a los indicadores operativos.
    /// </summary>
    public int InactiveAlertCount { get; set; }
}

/// <summary>
/// Resultado de la consulta de alertas.
/// </summary>
public class InventoryAlertResultDto
{
    public IReadOnlyList<InventoryAlertDto> Alerts { get; set; } = Array.Empty<InventoryAlertDto>();

    public InventoryAlertSummaryDto Summary { get; set; } = new();

    /// <summary>
    /// Productos activos con existencias y sin nivel mínimo configurado.
    /// </summary>
    public IReadOnlyList<ProductStockLevelDto> PendingConfiguration { get; set; } = Array.Empty<ProductStockLevelDto>();

    public InventoryAlertFilterDto Filter { get; set; } = new();

    public bool IsSuccessful { get; set; }

    public string? ErrorMessage { get; set; }
}
