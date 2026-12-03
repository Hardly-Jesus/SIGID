using SIGID.Application.DTOs.Reports;
using SIGID.Application.DTOs.Sales;
using SIGID.Domain.Entities;

namespace SIGID.Application.Interfaces.Repositories;

public interface ISaleRepository
{
    /// <summary>
    /// Guarda la venta junto con sus detalles. Después de guardar, sale.Id queda asignado.
    /// </summary>
    Task AddAsync(Sale sale, CancellationToken cancellationToken = default);

    /// <summary>
    /// Venta con sus detalles y los productos de cada detalle.
    /// </summary>
    Task<Sale?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Sale?> GetByRequestIdAsync(Guid requestId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SaleDetail>> GetDetailsAsync(int saleId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta ventas combinando filtros opcionales. Siempre ordena de la más reciente a la más antigua.
    /// </summary>
    Task<IReadOnlyList<Sale>> SearchAsync(
        int? productId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Una página del historial de ventas filtrado (más recientes primero) y el total de ventas.
    /// </summary>
    Task<(IReadOnlyList<Sale> Items, int TotalCount)> SearchPageAsync(
        int? productId, DateTime? fromDate, DateTime? toDate,
        int page, int pageSize, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Sale>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Sale>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Sale>> GetByProductAsync(int productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cantidades vendidas por producto y día dentro de un período (para el futuro análisis de demanda).
    /// </summary>
    Task<IReadOnlyList<ProductSalesByDayDto>> GetSoldQuantitiesByDayAsync(DateTime fromDate, DateTime toDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cantidad vendida por día de un solo producto (EP-05). Solo cuenta los detalles de ese producto.
    /// Los días sin ventas no aparecen.
    /// </summary>
    Task<IReadOnlyDictionary<DateTime, int>> GetDailyQuantitiesAsync(int productId, DateTime fromDate, DateTime toDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Fecha de la primera venta registrada en el sistema (null si todavía no hay ventas).
    /// Desde ese día SIGID tiene información de ventas.
    /// </summary>
    Task<DateTime?> GetFirstSaleDateAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Fecha de la primera venta registrada de un producto (null si nunca se vendió).
    /// </summary>
    Task<DateTime?> GetFirstSaleDateAsync(int productId, CancellationToken cancellationToken = default);

    // ---------- Sprint 5 (EP-07): indicadores y reportes ----------
    // Los límites son [fromDate, toDateExclusive): incluyen todo el último día del período.

    // Con productId solo se consideran las ventas que incluyen ese producto (cada una una vez)
    // y, en las cantidades, solo las líneas de ese producto.

    /// <summary>
    /// Cantidad de ventas registradas en el período (cada venta una sola vez, aunque tenga varios detalles).
    /// </summary>
    Task<int> CountInPeriodAsync(DateTime fromDate, DateTime toDateExclusive, int? productId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Fecha y hora de cada venta del período (para agrupar por día, semana o mes).
    /// </summary>
    Task<IReadOnlyList<DateTime>> GetDatesInPeriodAsync(DateTime fromDate, DateTime toDateExclusive, int? productId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cantidad vendida por producto en el período, calculada en la base de datos a partir de los detalles.
    /// </summary>
    Task<IReadOnlyList<ProductSoldQuantityDto>> GetSoldQuantitiesByProductAsync(DateTime fromDate, DateTime toDateExclusive, int? productId = null, CancellationToken cancellationToken = default);
}
