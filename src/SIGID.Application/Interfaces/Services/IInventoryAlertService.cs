using SIGID.Application.DTOs.Inventory;

namespace SIGID.Application.Interfaces.Services;

/// <summary>
/// Alertas de productos agotados o con existencias bajas (HU-23).
/// Solo consulta: no modifica existencias, movimientos ni ventas.
/// </summary>
public interface IInventoryAlertService
{
    Task<InventoryAlertResultDto> GetAlertsAsync(InventoryAlertFilterDto filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Alerta activa de un producto, o null si no tiene ninguna.
    /// </summary>
    InventoryAlertDto? ToAlert(ProductStockLevelDto level);
}
