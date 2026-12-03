namespace SIGID.Application.Services.Products;

/// <summary>
/// Reglas de las unidades de medida usadas en SIGID (HU-22 y HU-24).
/// </summary>
public static class UnitOfMeasureRules
{
    // Unidades que se miden (peso, volumen, longitud). Las demás se cuentan por piezas completas.
    private static readonly HashSet<string> MeasuredUnits = new(StringComparer.OrdinalIgnoreCase) { "KG", "G", "LT", "ML", "M" };

    /// <summary>
    /// true si la unidad se cuenta por piezas completas (UND, CAJA, PAQ, DOC...).
    /// Una unidad desconocida se trata como indivisible, que es la opción más prudente.
    /// </summary>
    public static bool IsCountable(string? unit) => !MeasuredUnits.Contains(unit?.Trim() ?? string.Empty);

    /// <summary>
    /// SIGID guarda las existencias como números enteros en todas las unidades (Product.CurrentStock es int),
    /// por eso los mínimos y las recomendaciones también se expresan en cantidades enteras.
    /// </summary>
    public static bool AllowsFractions(string? unit) => false;

    /// <summary>
    /// Mensaje cuando se escribe una cantidad con decimales para el producto.
    /// </summary>
    public static string WholeNumberMessage(string? unit) => IsCountable(unit)
        ? "Este producto se cuenta por unidades completas. Introduce un número entero."
        : $"SIGID registra las existencias de este producto en cantidades enteras de {unit?.Trim().ToUpperInvariant()}. Introduce un número entero.";
}
