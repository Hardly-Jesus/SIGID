using SIGID.Application.DTOs.Dashboard;

namespace SIGID.Application.DTOs;

/// <summary>
/// Indicadores del dashboard calculados a partir de los datos reales.
/// </summary>
public class DashboardSummaryDto
{
    public int TotalProducts { get; set; }

    public int ActiveProducts { get; set; }

    public int TotalCategories { get; set; }

    public int TotalSuppliers { get; set; }

    public int OutOfStockProducts { get; set; }

    public int LowStockProducts { get; set; }

    public int TotalUnitsInStock { get; set; }

    /// <summary>
    /// Productos activos que requieren atención (sin existencias o con stock bajo).
    /// </summary>
    public IReadOnlyList<ProductDto> ProductsNeedingAttention { get; set; } = Array.Empty<ProductDto>();

    public IReadOnlyList<InventoryMovementDto> RecentMovements { get; set; } = Array.Empty<InventoryMovementDto>();

    // ---------- Sprint 5 (HU-25): indicadores agrupados y período ----------

    public DashboardProductIndicatorsDto ProductIndicators { get; set; } = new();

    public DashboardInventoryIndicatorsDto InventoryIndicators { get; set; } = new();

    /// <summary>
    /// Indicadores que dependen del período seleccionado.
    /// </summary>
    public DashboardSalesIndicatorsDto SalesIndicators { get; set; } = new();

    public DashboardMovementIndicatorsDto MovementIndicators { get; set; } = new();

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    /// <summary>
    /// true si se aplicó el período inicial (últimos 30 días).
    /// </summary>
    public bool IsDefaultPeriod { get; set; }

    /// <summary>
    /// Momento del cálculo: los indicadores se consultan de nuevo en cada visita.
    /// </summary>
    public DateTime CalculatedAt { get; set; }

    /// <summary>
    /// Error del filtro de fechas (los indicadores globales se muestran igual).
    /// </summary>
    public string? PeriodErrorMessage { get; set; }

    /// <summary>
    /// Error al consultar los indicadores del período o las alertas.
    /// </summary>
    public string? PeriodQueryErrorMessage { get; set; }

    public string? AlertsErrorMessage { get; set; }

    public bool IsSuccessful { get; set; } = true;

    public string? ErrorMessage { get; set; }
}
