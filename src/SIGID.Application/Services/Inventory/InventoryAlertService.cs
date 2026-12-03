using SIGID.Domain.Enums;
using SIGID.Application.DTOs.Inventory;
using SIGID.Application.Interfaces.Repositories;
using SIGID.Application.Interfaces.Services;

namespace SIGID.Application.Services.Inventory;

/// <summary>
/// Calcula las alertas al consultar, con las existencias y los mínimos actuales (HU-23).
/// Así las alertas siempre reflejan entradas, salidas, ventas y cambios de mínimo sin guardar registros aparte.
/// </summary>
public class InventoryAlertService : IInventoryAlertService
{
    public const string QueryErrorMessage = "No pudimos consultar las alertas en este momento. Actualiza la página o inténtalo de nuevo en unos minutos.";

    private readonly IProductRepository _productRepository;

    public InventoryAlertService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<InventoryAlertResultDto> GetAlertsAsync(InventoryAlertFilterDto filter, CancellationToken cancellationToken = default)
    {
        var result = new InventoryAlertResultDto { Filter = filter };

        if (filter.AlertType.HasValue && !Enum.IsDefined(filter.AlertType.Value))
        {
            result.ErrorMessage = "Selecciona un tipo de alerta válido.";
            return result;
        }

        IReadOnlyList<ProductStockLevelDto> levels;
        try
        {
            levels = await _productRepository.GetStockLevelsAsync(filter.IncludeInactive, filter.SearchTerm?.Trim(), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            result.ErrorMessage = QueryErrorMessage;
            return result;
        }

        // Un producto aparece una sola vez: cada producto tiene como máximo una alerta.
        var alerts = levels
            .GroupBy(l => l.ProductId).Select(g => g.First())
            .Select(ToAlert)
            .Where(a => a is not null)
            .Select(a => a!)
            .ToList();

        var active = alerts.Where(a => a.IsActive).ToList();
        result.Summary = new InventoryAlertSummaryDto
        {
            OutOfStockCount = active.Count(a => a.AlertType == InventoryAlertType.OutOfStock),
            LowStockCount = active.Count(a => a.AlertType == InventoryAlertType.LowStock),
            NearMinimumCount = active.Count(a => a.AlertType == InventoryAlertType.NearMinimum),
            TotalAlerts = active.Count,
            InactiveAlertCount = alerts.Count - active.Count,
            PendingConfigurationCount = levels.Count(l => l.IsActive && StockLevelRules.Classify(l) == StockStatus.PendingConfiguration)
        };

        result.Alerts = Order(alerts.Where(a => filter.AlertType is null || a.AlertType == filter.AlertType));
        result.PendingConfiguration = levels
            .Where(l => l.IsActive && StockLevelRules.Classify(l) == StockStatus.PendingConfiguration)
            .ToList();
        result.IsSuccessful = true;
        return result;
    }

    public InventoryAlertDto? ToAlert(ProductStockLevelDto level)
    {
        var type = StockLevelRules.Classify(level) switch
        {
            StockStatus.OutOfStock => InventoryAlertType.OutOfStock,
            StockStatus.Low => InventoryAlertType.LowStock,
            StockStatus.NearMinimum => InventoryAlertType.NearMinimum,
            _ => (InventoryAlertType?)null
        };

        if (type is null)
            return null;

        return new InventoryAlertDto
        {
            ProductId = level.ProductId,
            SKU = level.SKU,
            ProductName = level.ProductName,
            CategoryName = level.CategoryName,
            CurrentStock = level.CurrentStock,
            MinimumStock = level.MinimumStock,
            IsMinimumStockConfigured = level.IsMinimumStockConfigured,
            UnitOfMeasure = level.UnitOfMeasure,
            AlertType = type.Value,
            Priority = (int)type.Value,
            IsActive = level.IsActive
        };
    }

    /// <summary>
    /// Orden: agotados (rojo), existencias bajas (naranja) y próximos al mínimo (amarillo). Dentro de cada grupo,
    /// los activos antes que los inactivos; luego los que están más por debajo (o menos por encima) del mínimo, por nombre y por código.
    /// </summary>
    internal static IReadOnlyList<InventoryAlertDto> Order(IEnumerable<InventoryAlertDto> alerts)
    {
        return alerts
            .OrderBy(a => a.Priority)
            .ThenBy(a => a.IsActive ? 0 : 1)
            .ThenBy(a => a.CurrentStock - a.MinimumStock)
            .ThenBy(a => a.ProductName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(a => a.ProductId)
            .ToList();
    }
}
