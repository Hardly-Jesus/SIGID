using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGID.Application.DTOs.Reports;
using SIGID.Application.Interfaces.Services;
using SIGID.Web.ViewModels;

namespace SIGID.Web.Controllers;

/// <summary>
/// Reportes de ventas y movimientos por períodos (HU-26). Solo consulta: los cálculos están en IReportService.
/// </summary>
[Authorize]
public class ReportsController : Controller
{
    private readonly IReportService _reportService;
    private readonly IProductService _productService;

    public ReportsController(IReportService reportService, IProductService productService)
    {
        _reportService = reportService;
        _productService = productService;
    }

    // GET: /Reports?type=Sales&startDate=2026-11-01&endDate=2026-11-19&groupBy=Week
    // GET: /Reports?type=Movements&productId=3&movementType=Exit
    public async Task<IActionResult> Index(ReportsFilterViewModel filter, CancellationToken cancellationToken)
    {
        var model = new ReportsViewModel
        {
            Filter = filter,
            Products = await _productService.GetAllAsync(cancellationToken)
        };

        if (!ModelState.IsValid)
        {
            model.ErrorMessage = "Revisa los filtros: hay valores que no son válidos (fechas, tipo de reporte, agrupación o tipo de movimiento).";
            return View(model);
        }

        var page = Math.Max(1, filter.Page);
        // Los filtros se conservan al paginar y al volver del detalle de una venta.
        var routeValues = new Dictionary<string, string?>
        {
            ["type"] = filter.Type.ToString(),
            ["startDate"] = filter.StartDate?.ToString("yyyy-MM-dd"),
            ["endDate"] = filter.EndDate?.ToString("yyyy-MM-dd"),
            ["productId"] = filter.ProductId?.ToString()
        };

        if (filter.Type == ReportType.Movements)
        {
            var result = await _reportService.GetMovementReportAsync(new InventoryMovementReportFilterDto
            {
                StartDate = filter.StartDate,
                EndDate = filter.EndDate,
                ProductId = filter.ProductId,
                MovementType = filter.MovementType,
                Page = page,
                PageSize = PagerViewModel.DefaultPageSize
            }, cancellationToken);

            model.Movements = result;
            model.ErrorMessage = result.IsSuccessful ? null : result.ErrorMessage;
            routeValues["movementType"] = filter.MovementType?.ToString();
            model.Pager = Pager(result.Page, result.TotalPages, result.TotalCount, "movimientos", routeValues);
        }
        else
        {
            var result = await _reportService.GetSalesReportAsync(new SalesReportFilterDto
            {
                StartDate = filter.StartDate,
                EndDate = filter.EndDate,
                GroupBy = filter.GroupBy,
                ProductId = filter.ProductId,
                Page = page,
                PageSize = PagerViewModel.DefaultPageSize
            }, cancellationToken);

            model.Sales = result;
            model.ErrorMessage = result.IsSuccessful ? null : result.ErrorMessage;
            routeValues["groupBy"] = filter.GroupBy.ToString();
            model.Pager = Pager(result.Page, result.TotalPages, result.TotalCount, "ventas", routeValues);
        }

        return View(model);
    }

    private static PagerViewModel Pager(int page, int totalPages, int totalCount, string itemsName, Dictionary<string, string?> routeValues) => new()
    {
        Page = page,
        TotalPages = totalPages,
        TotalCount = totalCount,
        PageSize = PagerViewModel.DefaultPageSize,
        ItemsName = itemsName,
        RouteValues = routeValues
    };
}
