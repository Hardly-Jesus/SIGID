using System.Globalization;
using SIGID.Application.DTOs.Reports;
using SIGID.Application.Services.Products;

namespace SIGID.Web.Extensions;

/// <summary>
/// Formatea cantidades de varios productos sin sumar unidades de medida distintas.
/// También reúne el formato de los números de las pantallas del Sprint 5 (conteos, cantidades y estimaciones),
/// para que todas usen el mismo criterio. Solo cambia la presentación: los valores guardados no se redondean.
/// </summary>
public static class QuantityFormat
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es");

    /// <summary>
    /// Total por unidad de medida, por ejemplo "9 UND" o "5 UND · 2 CAJA".
    /// </summary>
    public static string TotalsByUnit(IEnumerable<(int Quantity, string Unit)> items)
    {
        return string.Join(" · ", items
            .GroupBy(i => i.Unit)
            .Select(g => $"{g.Sum(i => i.Quantity)} {g.Key}"));
    }

    public static string Products(int count) => count == 1 ? "1 producto" : $"{count} productos";

    /// <summary>
    /// Conteo de elementos (productos, ventas, movimientos, alertas): siempre entero, con separador de miles.
    /// </summary>
    public static string Count(int value) => value.ToString("#,##0", Spanish);

    /// <summary>
    /// Cantidad registrada (existencias, mínimos, unidades vendidas): entera, como se guarda en SIGID.
    /// </summary>
    public static string Quantity(int value, string unit) => $"{Count(value)} {unit}";

    /// <summary>
    /// Totales por unidad de medida, por ejemplo "1.240 UND · 85 FUNDA".
    /// </summary>
    public static string Units(IEnumerable<UnitQuantityDto> totals)
    {
        var text = string.Join(" · ", totals.Select(t => Quantity(t.Quantity, t.UnitOfMeasure)));
        return text.Length == 0 ? "0" : text;
    }

    /// <summary>
    /// Demanda estimada redondeada para leerla fácilmente: entera en unidades indivisibles
    /// y con un decimal en las medibles. Siempre con "≈" para recordar que es una estimación.
    /// </summary>
    public static string Estimate(double? value, string unit)
    {
        var number = EstimateNumber(value, unit);
        return number == "—" ? number : $"{number} {unit}";
    }

    /// <summary>
    /// Solo el número de la estimación, por ejemplo "≈ 16" (la unidad se muestra aparte).
    /// </summary>
    public static string EstimateNumber(double? value, string unit)
    {
        if (value is null || !double.IsFinite(value.Value))
            return "—";

        var text = UnitOfMeasureRules.IsCountable(unit)
            ? Math.Round(value.Value, MidpointRounding.AwayFromZero).ToString("#,##0", Spanish)
            : value.Value.ToString("#,##0.#", Spanish);
        return $"≈ {text}";
    }

    /// <summary>
    /// Promedio diario estimado: con un decimal, porque suele ser menor que una unidad por día
    /// (por ejemplo "≈ 0,4"). Redondearlo a entero ocultaría la demanda de los productos de baja rotación.
    /// </summary>
    public static string EstimateRate(double? value)
        => value is null || !double.IsFinite(value.Value) ? "—" : $"≈ {value.Value.ToString("#,##0.#", Spanish)}";

    /// <summary>
    /// Valor exacto con 2 decimales (para mostrar el detalle del cálculo).
    /// </summary>
    public static string Exact(double value) => value.ToString("#,##0.00", Spanish);

    public static string Exact(decimal value) => value.ToString("#,##0.00", Spanish);

    /// <summary>
    /// Cantidad recomendada: ya viene redondeada hacia arriba por el servicio (HU-24); aquí no se vuelve a redondear.
    /// </summary>
    public static string Recommended(decimal? value, string unit)
        => value is null ? "—" : $"{RecommendedNumber(value)} {unit}";

    public static string RecommendedNumber(decimal? value) => value is null ? "—" : value.Value.ToString("#,##0.##", Spanish);
}
