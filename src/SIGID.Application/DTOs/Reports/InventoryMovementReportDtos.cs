using SIGID.Domain.Enums;

namespace SIGID.Application.DTOs.Reports;

/// <summary>
/// Filtros del reporte de movimientos (HU-26). MovementType null = entradas y salidas.
/// </summary>
public class InventoryMovementReportFilterDto
{
    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public int? ProductId { get; set; }

    public MovementType? MovementType { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 50;
}

public class InventoryMovementReportItemDto
{
    public int MovementId { get; set; }

    public DateTime MovementDate { get; set; }

    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string SKU { get; set; } = string.Empty;

    public MovementType MovementType { get; set; }

    public int Quantity { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public int StockAfter { get; set; }

    public string? Description { get; set; }

    /// <summary>
    /// Venta que generó el movimiento (null en entradas y salidas manuales).
    /// </summary>
    public int? SaleId { get; set; }
}

public class InventoryMovementReportSummaryDto
{
    public int TotalMovements { get; set; }

    public int TotalEntries { get; set; }

    public int TotalExits { get; set; }

    /// <summary>
    /// Salidas registradas por ventas (incluidas en TotalExits).
    /// </summary>
    public int ExitsFromSales { get; set; }

    /// <summary>
    /// Unidades movidas por producto: cada producto con su unidad de medida.
    /// </summary>
    public IReadOnlyList<ProductMovementTotalsDto> ByProduct { get; set; } = Array.Empty<ProductMovementTotalsDto>();
}

public class InventoryMovementReportResultDto
{
    public InventoryMovementReportFilterDto Filter { get; set; } = new();

    public ReportPeriodDto? Period { get; set; }

    public IReadOnlyList<InventoryMovementReportItemDto> Movements { get; set; } = Array.Empty<InventoryMovementReportItemDto>();

    public int Page { get; set; } = 1;

    public int TotalPages { get; set; } = 1;

    /// <summary>
    /// Registros del listado con los filtros aplicados (para la paginación).
    /// </summary>
    public int TotalCount { get; set; }

    public int PageSize { get; set; } = 50;

    public InventoryMovementReportSummaryDto Summary { get; set; } = new();

    public bool IsSuccessful { get; set; }

    public string? ErrorMessage { get; set; }
}
