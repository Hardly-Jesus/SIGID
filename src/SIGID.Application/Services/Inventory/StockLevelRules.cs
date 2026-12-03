using SIGID.Application.DTOs.Inventory;
using SIGID.Domain.Enums;
using SIGID.Domain.Rules;

namespace SIGID.Application.Services.Inventory;

/// <summary>
/// Acceso desde Application a la regla única de clasificación de existencias (SIGID.Domain.Rules.StockRules).
/// Las alertas, las recomendaciones y el dashboard la usan para no repetir la lógica.
/// </summary>
public static class StockLevelRules
{
    public static StockStatus Classify(int currentStock, int minimumStock, bool isMinimumConfigured)
        => StockRules.Classify(currentStock, minimumStock, isMinimumConfigured);

    public static StockStatus Classify(ProductStockLevelDto level)
        => Classify(level.CurrentStock, level.MinimumStock, level.IsMinimumStockConfigured);
}
