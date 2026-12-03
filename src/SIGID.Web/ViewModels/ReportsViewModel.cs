using SIGID.Application.DTOs;
using SIGID.Application.DTOs.Demand;
using SIGID.Application.DTOs.Reports;
using SIGID.Domain.Enums;

namespace SIGID.Web.ViewModels;

public enum ReportType
{
    Sales = 1,
    Movements = 2
}

/// <summary>
/// Filtros de la pantalla de reportes (HU-26). Se leen de la URL para conservarlos.
/// </summary>
public class ReportsFilterViewModel
{
    public ReportType Type { get; set; } = ReportType.Sales;

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public SalesGrouping GroupBy { get; set; } = SalesGrouping.Day;

    public int? ProductId { get; set; }

    public MovementType? MovementType { get; set; }

    public int Page { get; set; } = 1;
}

public class ReportsViewModel
{
    public ReportsFilterViewModel Filter { get; set; } = new();

    public IReadOnlyList<ProductDto> Products { get; set; } = Array.Empty<ProductDto>();

    public SalesReportResultDto? Sales { get; set; }

    public InventoryMovementReportResultDto? Movements { get; set; }

    public PagerViewModel? Pager { get; set; }

    public string? ErrorMessage { get; set; }

    public ReportPeriodDto? Period => Sales?.Period ?? Movements?.Period;
}
