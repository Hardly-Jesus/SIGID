using SIGID.Application.DTOs.Demand;
using SIGID.Application.DTOs.Sales;

namespace SIGID.Application.DTOs.Reports;

/// <summary>
/// Filtros del reporte de ventas (HU-26).
/// </summary>
public class SalesReportFilterDto
{
    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public SalesGrouping GroupBy { get; set; } = SalesGrouping.Day;

    /// <summary>
    /// null = todos los productos. Con un producto: ventas que lo incluyen y solo sus cantidades.
    /// </summary>
    public int? ProductId { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 50;
}

/// <summary>
/// Venta del reporte. SIGID no registra precios, por eso no hay importe: se informan productos y unidades.
/// </summary>
public class SalesReportItemDto
{
    public int SaleId { get; set; }

    public DateTime SaleDate { get; set; }

    public int ProductCount { get; set; }

    /// <summary>
    /// Unidades de la venta por unidad de medida. Si el reporte se filtra por producto, solo las de ese producto.
    /// </summary>
    public IReadOnlyList<UnitQuantityDto> Units { get; set; } = Array.Empty<UnitQuantityDto>();

    public IReadOnlyList<SaleHistoryItemDto> Items { get; set; } = Array.Empty<SaleHistoryItemDto>();
}

/// <summary>
/// Ventas de un día, semana o mes.
/// </summary>
public class SalesByPeriodDto
{
    public DateTime PeriodStart { get; set; }

    public DateTime PeriodEnd { get; set; }

    public int SalesCount { get; set; }
}

public class SalesReportSummaryDto
{
    public int TotalSales { get; set; }

    /// <summary>
    /// Unidades vendidas por unidad de medida.
    /// </summary>
    public IReadOnlyList<UnitQuantityDto> UnitsSold { get; set; } = Array.Empty<UnitQuantityDto>();

    public IReadOnlyList<SalesByPeriodDto> SalesByPeriod { get; set; } = Array.Empty<SalesByPeriodDto>();

    public IReadOnlyList<TopSellingGroupDto> TopSellingProducts { get; set; } = Array.Empty<TopSellingGroupDto>();
}

public class SalesReportResultDto
{
    public SalesReportFilterDto Filter { get; set; } = new();

    public ReportPeriodDto? Period { get; set; }

    public IReadOnlyList<SalesReportItemDto> Sales { get; set; } = Array.Empty<SalesReportItemDto>();

    public int Page { get; set; } = 1;

    public int TotalPages { get; set; } = 1;

    /// <summary>
    /// Registros del listado con los filtros aplicados (para la paginación).
    /// </summary>
    public int TotalCount { get; set; }

    public int PageSize { get; set; } = 50;

    public SalesReportSummaryDto Summary { get; set; } = new();

    public bool IsSuccessful { get; set; }

    public string? ErrorMessage { get; set; }
}
