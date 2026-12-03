namespace SIGID.Application.DTOs.Reports;

/// <summary>
/// Período de un reporte o indicador. Las fechas incluyen el día completo.
/// </summary>
public class ReportPeriodFilterDto
{
    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }
}

/// <summary>
/// Período ya validado.
/// </summary>
public class ReportPeriodDto
{
    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    /// <summary>
    /// true si no se indicaron fechas y se aplicó el período inicial (últimos 30 días).
    /// </summary>
    public bool IsDefault { get; set; }

    public int DayCount => (EndDate - StartDate).Days + 1;
}

/// <summary>
/// Cantidad total de una unidad de medida. Las unidades distintas nunca se suman entre sí.
/// </summary>
public class UnitQuantityDto
{
    public string UnitOfMeasure { get; set; } = string.Empty;

    public int Quantity { get; set; }

    /// <summary>
    /// Productos que aportan a esta cantidad.
    /// </summary>
    public int ProductCount { get; set; }
}

/// <summary>
/// Cantidad vendida de un producto en un período (desde los detalles de venta).
/// </summary>
public class ProductSoldQuantityDto
{
    public int ProductId { get; set; }

    public string SKU { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string UnitOfMeasure { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public int Quantity { get; set; }

    /// <summary>
    /// Ventas distintas en las que aparece el producto.
    /// </summary>
    public int SalesCount { get; set; }
}

/// <summary>
/// Productos más vendidos de una misma unidad de medida: solo se comparan cantidades de la misma unidad.
/// </summary>
public class TopSellingGroupDto
{
    public string UnitOfMeasure { get; set; } = string.Empty;

    public IReadOnlyList<ProductSoldQuantityDto> Products { get; set; } = Array.Empty<ProductSoldQuantityDto>();
}

/// <summary>
/// Cantidad de movimientos de cada tipo en un período.
/// </summary>
public class MovementCountsDto
{
    public int Entries { get; set; }

    public int Exits { get; set; }

    /// <summary>
    /// Salidas generadas por ventas (parte de Exits).
    /// </summary>
    public int ExitsFromSales { get; set; }

    public int Total => Entries + Exits;
}

/// <summary>
/// Movimientos de un producto en un período: número de registros y unidades, separados por tipo.
/// </summary>
public class ProductMovementTotalsDto
{
    public int ProductId { get; set; }

    public string SKU { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string UnitOfMeasure { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public int EntryCount { get; set; }

    public int ExitCount { get; set; }

    public int EntryQuantity { get; set; }

    public int ExitQuantity { get; set; }
}
