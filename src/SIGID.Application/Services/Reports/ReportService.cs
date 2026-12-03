using SIGID.Application.DTOs;
using SIGID.Application.DTOs.Demand;
using SIGID.Application.DTOs.Reports;
using SIGID.Application.DTOs.Sales;
using SIGID.Application.Exceptions;
using SIGID.Application.Interfaces.Repositories;
using SIGID.Application.Interfaces.Services;
using SIGID.Domain.Enums;

namespace SIGID.Application.Services.Reports;

/// <summary>
/// Reportes de ventas y movimientos por períodos (HU-26).
/// Los listados reutilizan los historiales existentes (HU-16 y EP-03); los totales se calculan en la base de datos
/// con las mismas consultas que usa el dashboard (HU-25), para que ambos coincidan.
/// </summary>
public class ReportService : IReportService
{
    public const string QueryErrorMessage = "No pudimos generar el reporte en este momento. Revisa los filtros e inténtalo de nuevo.";
    private const int TopProductsPerUnit = 10;

    private readonly ISaleService _saleService;
    private readonly IInventoryService _inventoryService;
    private readonly ISaleRepository _saleRepository;
    private readonly IInventoryMovementRepository _movementRepository;
    private readonly IProductRepository _productRepository;
    private readonly TimeProvider _timeProvider;

    public ReportService(
        ISaleService saleService,
        IInventoryService inventoryService,
        ISaleRepository saleRepository,
        IInventoryMovementRepository movementRepository,
        IProductRepository productRepository,
        TimeProvider timeProvider)
    {
        _saleService = saleService;
        _inventoryService = inventoryService;
        _saleRepository = saleRepository;
        _movementRepository = movementRepository;
        _productRepository = productRepository;
        _timeProvider = timeProvider;
    }

    public async Task<SalesReportResultDto> GetSalesReportAsync(SalesReportFilterDto filter, CancellationToken cancellationToken = default)
    {
        var result = new SalesReportResultDto { Filter = filter, PageSize = filter.PageSize };

        if (!Enum.IsDefined(filter.GroupBy))
            return Fail(result, "Selecciona una agrupación válida: día, semana o mes.");

        var (period, error) = ReportPeriodRules.Resolve(filter.StartDate, filter.EndDate, Today());
        if (period is null)
            return Fail(result, error!);

        result.Period = period;
        var from = period.StartDate;
        var to = ReportPeriodRules.EndExclusive(period);

        try
        {
            // Los productos inactivos también se pueden consultar: su historial se conserva.
            if (filter.ProductId.HasValue && await _productRepository.GetStockLevelAsync(filter.ProductId.Value, cancellationToken) is null)
                return Fail(result, "El producto seleccionado no existe. Elige otro producto o consulta todos.");

            // Listado: el mismo historial de ventas de la HU-16, filtrado por período y producto.
            var page = await _saleService.GetHistoryPageAsync(
                new SaleHistoryFilterDto { ProductId = filter.ProductId, StartDate = period.StartDate, EndDate = period.EndDate },
                filter.Page, filter.PageSize, cancellationToken);

            // Con un producto, los indicadores cuentan las ventas que lo incluyen y solo sus cantidades.
            var dates = await _saleRepository.GetDatesInPeriodAsync(from, to, filter.ProductId, cancellationToken);
            var sold = await _saleRepository.GetSoldQuantitiesByProductAsync(from, to, filter.ProductId, cancellationToken);

            result.Sales = page.Items.Select(sale => ToItem(sale, filter.ProductId)).ToList();
            result.TotalCount = page.TotalCount;
            result.Page = page.Page;
            result.TotalPages = page.TotalPages;
            result.Summary = new SalesReportSummaryDto
            {
                TotalSales = dates.Count,
                UnitsSold = ReportPeriodRules.ByUnit(sold, s => s.UnitOfMeasure, s => s.Quantity),
                SalesByPeriod = GroupSales(dates, period, filter.GroupBy),
                TopSellingProducts = ReportPeriodRules.TopSelling(sold, TopProductsPerUnit)
            };
        }
        catch (BusinessException ex)
        {
            return Fail(result, ex.Message);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Fail(result, QueryErrorMessage);
        }

        result.IsSuccessful = true;
        return result;
    }

    public async Task<InventoryMovementReportResultDto> GetMovementReportAsync(InventoryMovementReportFilterDto filter, CancellationToken cancellationToken = default)
    {
        var result = new InventoryMovementReportResultDto { Filter = filter, PageSize = filter.PageSize };

        if (filter.MovementType.HasValue && !Enum.IsDefined(filter.MovementType.Value))
            return Fail(result, "Selecciona un tipo de movimiento válido: entradas, salidas o ambos.");

        var (period, error) = ReportPeriodRules.Resolve(filter.StartDate, filter.EndDate, Today());
        if (period is null)
            return Fail(result, error!);

        result.Period = period;
        var from = period.StartDate;
        var to = ReportPeriodRules.EndExclusive(period);

        try
        {
            // Los productos inactivos también se pueden consultar: su historial se conserva.
            if (filter.ProductId.HasValue && await _productRepository.GetStockLevelAsync(filter.ProductId.Value, cancellationToken) is null)
                return Fail(result, "El producto seleccionado no existe. Elige otro producto o consulta todos.");

            // Listado: el mismo historial de movimientos de la EP-03.
            var page = await _inventoryService.GetHistoryPageAsync(new MovementFilterDto
            {
                ProductId = filter.ProductId,
                MovementType = filter.MovementType,
                FromDate = period.StartDate,
                ToDate = period.EndDate
            }, filter.Page, filter.PageSize, cancellationToken);

            var counts = await _movementRepository.CountByTypeAsync(filter.ProductId, from, to, cancellationToken);
            var byProduct = await _movementRepository.GetTotalsByProductAsync(filter.ProductId, filter.MovementType, from, to, cancellationToken);

            var entries = filter.MovementType is null or MovementType.Entry ? counts.Entries : 0;
            var exits = filter.MovementType is null or MovementType.Exit ? counts.Exits : 0;

            result.Movements = page.Items.Select(m => new InventoryMovementReportItemDto
            {
                MovementId = m.Id,
                MovementDate = m.Date,
                ProductId = m.ProductId,
                ProductName = m.ProductName,
                SKU = m.ProductSku,
                MovementType = m.MovementType,
                Quantity = m.Quantity,
                UnitOfMeasure = m.UnitOfMeasure,
                StockAfter = m.StockAfter,
                Description = m.Description,
                SaleId = m.SaleId
            }).ToList();
            result.TotalCount = page.TotalCount;
            result.Page = page.Page;
            result.TotalPages = page.TotalPages;
            result.Summary = new InventoryMovementReportSummaryDto
            {
                TotalEntries = entries,
                TotalExits = exits,
                ExitsFromSales = filter.MovementType is null or MovementType.Exit ? counts.ExitsFromSales : 0,
                TotalMovements = entries + exits,
                ByProduct = byProduct
            };
        }
        catch (BusinessException ex)
        {
            return Fail(result, ex.Message);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Fail(result, QueryErrorMessage);
        }

        result.IsSuccessful = true;
        return result;
    }

    /// <summary>
    /// Serie continua de períodos: los días, semanas (desde el lunes) o meses sin ventas aparecen con 0.
    /// La primera y la última agrupación se recortan al período elegido.
    /// </summary>
    internal static IReadOnlyList<SalesByPeriodDto> GroupSales(IEnumerable<DateTime> saleDates, ReportPeriodDto period, SalesGrouping groupBy)
    {
        var counts = saleDates
            .Where(d => d.Date >= period.StartDate && d.Date <= period.EndDate)
            .GroupBy(d => PeriodStart(d.Date, groupBy))
            .ToDictionary(g => g.Key, g => g.Count());

        var result = new List<SalesByPeriodDto>();
        for (var start = PeriodStart(period.StartDate, groupBy); start <= period.EndDate; start = Next(start, groupBy))
        {
            result.Add(new SalesByPeriodDto
            {
                PeriodStart = start < period.StartDate ? period.StartDate : start,
                PeriodEnd = Min(Next(start, groupBy).AddDays(-1), period.EndDate),
                SalesCount = counts.GetValueOrDefault(start)
            });
        }

        return result;
    }

    private static DateTime PeriodStart(DateTime date, SalesGrouping groupBy) => groupBy switch
    {
        SalesGrouping.Week => date.AddDays(-(((int)date.DayOfWeek + 6) % 7)),
        SalesGrouping.Month => new DateTime(date.Year, date.Month, 1),
        _ => date
    };

    private static DateTime Next(DateTime start, SalesGrouping groupBy) => groupBy switch
    {
        SalesGrouping.Week => start.AddDays(7),
        SalesGrouping.Month => start.AddMonths(1),
        _ => start.AddDays(1)
    };

    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;

    private static SalesReportItemDto ToItem(SaleHistoryDto sale, int? productId) => new()
    {
        SaleId = sale.Id,
        SaleDate = sale.Date,
        ProductCount = sale.ProductCount,
        Items = sale.Items,
        Units = ReportPeriodRules.ByUnit(sale.Items.Where(i => productId is null || i.ProductId == productId), i => i.UnitOfMeasure, i => i.Quantity)
    };

    private DateTime Today() => _timeProvider.GetLocalNow().Date;

    private static SalesReportResultDto Fail(SalesReportResultDto result, string message)
    {
        result.IsSuccessful = false;
        result.ErrorMessage = message;
        return result;
    }

    private static InventoryMovementReportResultDto Fail(InventoryMovementReportResultDto result, string message)
    {
        result.IsSuccessful = false;
        result.ErrorMessage = message;
        return result;
    }
}
