using SIGID.Application.DTOs.Replenishment;

namespace SIGID.Application.Services.Replenishment;

/// <summary>
/// Fórmula de reposición de la HU-24 (TASK 24.2 y 24.4):
///   Cantidad objetivo    = Demanda estimada del horizonte + Nivel mínimo
///   Cantidad recomendada = Máximo(0, Cantidad objetivo − Existencias actuales)
/// En unidades indivisibles la cantidad positiva se redondea hacia arriba a la unidad siguiente,
/// para no sugerir menos de lo necesario. No depende del modelo: se prueba con valores conocidos.
/// </summary>
public static class ReplenishmentCalculator
{
    public static ReplenishmentCalculation Calculate(int currentStock, int minimumStock, double estimatedDemand, bool wholeUnits)
    {
        if (currentStock < 0)
            return Invalid("Las existencias actuales no son válidas.");

        if (minimumStock < 0)
            return Invalid("El nivel mínimo no puede ser negativo.");

        if (double.IsNaN(estimatedDemand) || double.IsInfinity(estimatedDemand) || estimatedDemand < 0)
            return Invalid("La demanda estimada no es válida.");

        // La demanda se toma con 2 decimales (la precisión del pronóstico) para evitar
        // que restos de coma flotante, como 20,0000001, sumen una unidad al redondear hacia arriba.
        var demand = Math.Round((decimal)estimatedDemand, 2);
        return Build(demand + minimumStock, currentStock, wholeUnits);
    }

    /// <summary>
    /// Cálculo no predictivo: solo lo necesario para recuperar el nivel mínimo.
    /// </summary>
    public static ReplenishmentCalculation CalculateMinimumOnly(int currentStock, int minimumStock, bool wholeUnits)
    {
        if (currentStock < 0)
            return Invalid("Las existencias actuales no son válidas.");

        if (minimumStock < 0)
            return Invalid("El nivel mínimo no puede ser negativo.");

        return Build(minimumStock, currentStock, wholeUnits);
    }

    private static ReplenishmentCalculation Build(decimal target, int currentStock, bool wholeUnits)
    {
        var difference = target - currentStock;
        var recommended = difference <= 0
            ? 0
            : wholeUnits ? Math.Ceiling(difference) : Math.Ceiling(difference * 100) / 100;

        return new ReplenishmentCalculation
        {
            IsValid = true,
            TargetStock = target,
            UnroundedQuantity = Math.Max(0, difference),
            RecommendedQuantity = recommended
        };
    }

    private static ReplenishmentCalculation Invalid(string message) => new() { IsValid = false, ErrorMessage = message };
}
