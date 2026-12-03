using SIGID.Domain.Enums;

namespace SIGID.Domain.Rules;

/// <summary>
/// Regla de negocio única para clasificar las existencias (HU-22/HU-23, corrección 04A).
/// S = existencias actuales y M = nivel mínimo configurado, ambos en la unidad de medida del producto.
/// </summary>
public static class StockRules
{
    /// <summary>
    /// Margen de proximidad: con M &lt; S ≤ M + 3 el producto está "próximo al mínimo".
    /// Son 3 unidades de la propia unidad del producto (3 cajas, 3 fundas, 3 UND); no hay conversión entre unidades.
    /// </summary>
    public const int NearMinimumMargin = 3;

    public static StockStatus Classify(int currentStock, int minimumStock, bool isMinimumConfigured)
    {
        if (currentStock < 0 || minimumStock < 0)
            return StockStatus.InvalidData;

        // Agotado no depende del umbral: sin existencias el producto está agotado.
        if (currentStock == 0)
            return StockStatus.OutOfStock;

        // Sin un mínimo configurado no se inventa un umbral.
        if (!isMinimumConfigured)
            return StockStatus.PendingConfiguration;

        if (currentStock <= minimumStock)
            return StockStatus.Low;

        return currentStock <= minimumStock + NearMinimumMargin ? StockStatus.NearMinimum : StockStatus.Normal;
    }
}
