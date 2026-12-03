namespace SIGID.Domain.Enums;

/// <summary>
/// Situación de las existencias de un producto frente a su nivel mínimo.
/// Es la única clasificación de SIGID: la usan productos, alertas, reposición y dashboard (regla en StockRules).
/// </summary>
public enum StockStatus
{
    /// <summary>Agotado (rojo): existencias iguales a cero.</summary>
    OutOfStock = 0,

    /// <summary>Existencias bajas (naranja): mayores que cero y menores o iguales al mínimo.</summary>
    Low = 1,

    /// <summary>Sin alerta (verde): existencias mayores que el mínimo más el margen de proximidad.</summary>
    Normal = 2,

    /// <summary>Próximo al mínimo (amarillo): hasta el margen de proximidad por encima del mínimo.</summary>
    NearMinimum = 3,

    /// <summary>Con existencias, pero sin nivel mínimo configurado (gris): no se puede clasificar.</summary>
    PendingConfiguration = 4,

    /// <summary>Cantidades inválidas (por ejemplo, negativas): no se asigna ninguna alerta.</summary>
    InvalidData = 5
}
