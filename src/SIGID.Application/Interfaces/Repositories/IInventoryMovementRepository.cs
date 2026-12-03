using SIGID.Application.DTOs.Reports;
using SIGID.Domain.Entities;
using SIGID.Domain.Enums;

namespace SIGID.Application.Interfaces.Repositories;

public interface IInventoryMovementRepository
{
    /// <summary>
    /// Registra el movimiento y actualiza las existencias del producto en una sola transacción.
    /// En las salidas solo descuenta si hay existencias suficientes en ese momento.
    /// Devuelve false si la salida no pudo aplicarse por falta de existencias.
    /// </summary>
    Task<bool> RegisterAsync(InventoryMovement movement, CancellationToken cancellationToken = default);

    /// <summary>
    /// Existencias actuales del producto, o null si el producto no existe.
    /// </summary>
    Task<int?> GetCurrentStockAsync(int productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta movimientos combinando filtros opcionales.
    /// Siempre ordena del más reciente al más antiguo.
    /// </summary>
    Task<IReadOnlyList<InventoryMovement>> SearchAsync(
        int? productId = null,
        MovementType? movementType = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Una página del historial filtrado (más recientes primero) y el total de registros.
    /// </summary>
    Task<(IReadOnlyList<InventoryMovement> Items, int TotalCount)> SearchPageAsync(
        int? productId, MovementType? movementType, DateTime? fromDate, DateTime? toDate,
        int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>
    /// Suma de unidades que entraron y salieron con los filtros indicados (calculada en la base de datos).
    /// </summary>
    Task<(int Entries, int Exits)> GetQuantityTotalsAsync(
        int? productId, MovementType? movementType, DateTime? fromDate, DateTime? toDate,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryMovement>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryMovement>> GetByProductAsync(int productId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryMovement>> GetByTypeAsync(MovementType movementType, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryMovement>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryMovement>> GetRecentAsync(int count, CancellationToken cancellationToken = default);

    // ---------- Sprint 5 (EP-07): indicadores y reportes ([fromDate, toDateExclusive)) ----------

    /// <summary>
    /// Número de entradas y salidas del período (y cuántas salidas vienen de ventas).
    /// </summary>
    Task<MovementCountsDto> CountByTypeAsync(int? productId, DateTime fromDate, DateTime toDateExclusive, CancellationToken cancellationToken = default);

    /// <summary>
    /// Movimientos y unidades por producto en el período, separados por tipo (calculado en la base de datos).
    /// </summary>
    Task<IReadOnlyList<ProductMovementTotalsDto>> GetTotalsByProductAsync(int? productId, MovementType? movementType, DateTime fromDate, DateTime toDateExclusive, CancellationToken cancellationToken = default);
}
