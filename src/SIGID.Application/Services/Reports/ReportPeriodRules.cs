using SIGID.Application.DTOs.Reports;

namespace SIGID.Application.Services.Reports;

/// <summary>
/// Validación común del período de los indicadores del dashboard (HU-25) y de los reportes (HU-26),
/// para que ambos cuenten exactamente los mismos registros.
/// </summary>
public static class ReportPeriodRules
{
    /// <summary>
    /// Período inicial cuando no se indican fechas: los últimos 30 días, incluido hoy.
    /// </summary>
    public const int DefaultDays = 30;

    /// <summary>
    /// Máximo de días por consulta (3 años).
    /// </summary>
    public const int MaxDays = 1096;

    public static (ReportPeriodDto? Period, string? Error) Resolve(DateTime? startDate, DateTime? endDate, DateTime today)
    {
        today = today.Date;

        if (startDate is null && endDate is null)
            return (new ReportPeriodDto { StartDate = today.AddDays(-(DefaultDays - 1)), EndDate = today, IsDefault = true }, null);

        var end = (endDate ?? today).Date;
        var start = (startDate ?? end.AddDays(-(DefaultDays - 1))).Date;

        if (start > end)
            return (null, "La fecha inicial no puede ser posterior a la final. Revisa el período seleccionado.");

        if (end > today)
            return (null, $"La fecha final no puede ser posterior a hoy ({today:dd/MM/yyyy}). Revisa el período seleccionado.");

        if ((end - start).Days + 1 > MaxDays)
            return (null, "El período no puede superar 3 años. Elige un rango de fechas más corto.");

        return (new ReportPeriodDto { StartDate = start, EndDate = end }, null);
    }

    /// <summary>
    /// Límite superior exclusivo: incluye todos los registros del último día, hasta las 23:59:59.
    /// </summary>
    public static DateTime EndExclusive(ReportPeriodDto period) => period.EndDate.Date.AddDays(1);

    /// <summary>
    /// Agrupa cantidades por unidad de medida sin mezclar unidades distintas.
    /// </summary>
    public static IReadOnlyList<UnitQuantityDto> ByUnit<T>(IEnumerable<T> items, Func<T, string> unit, Func<T, int> quantity)
    {
        return items
            .GroupBy(unit, StringComparer.OrdinalIgnoreCase)
            .Select(g => new UnitQuantityDto { UnitOfMeasure = g.Key.ToUpperInvariant(), Quantity = g.Sum(quantity), ProductCount = g.Count() })
            .OrderByDescending(u => u.ProductCount).ThenBy(u => u.UnitOfMeasure)
            .ToList();
    }

    /// <summary>
    /// Productos más vendidos por unidad de medida: dentro de cada unidad, de mayor a menor cantidad.
    /// Las unidades se ordenan por la cantidad de productos vendidos.
    /// </summary>
    public static IReadOnlyList<TopSellingGroupDto> TopSelling(IEnumerable<ProductSoldQuantityDto> sold, int perUnit)
    {
        return sold
            .Where(s => s.Quantity > 0)
            .GroupBy(s => s.UnitOfMeasure.ToUpperInvariant())
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
            .Select(g => new TopSellingGroupDto
            {
                UnitOfMeasure = g.Key,
                Products = g.OrderByDescending(s => s.Quantity).ThenByDescending(s => s.SalesCount).ThenBy(s => s.ProductName).ThenBy(s => s.ProductId)
                    .Take(perUnit).ToList()
            })
            .ToList();
    }
}
