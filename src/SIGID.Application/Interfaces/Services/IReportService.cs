using SIGID.Application.DTOs.Reports;

namespace SIGID.Application.Interfaces.Services;

/// <summary>
/// Reportes de ventas y movimientos por períodos (HU-26). Solo lectura.
/// </summary>
public interface IReportService
{
    Task<SalesReportResultDto> GetSalesReportAsync(SalesReportFilterDto filter, CancellationToken cancellationToken = default);

    Task<InventoryMovementReportResultDto> GetMovementReportAsync(InventoryMovementReportFilterDto filter, CancellationToken cancellationToken = default);
}
