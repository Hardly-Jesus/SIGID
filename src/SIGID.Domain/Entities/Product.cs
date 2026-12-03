using SIGID.Domain.Enums;
using SIGID.Domain.Rules;

namespace SIGID.Domain.Entities;

/// <summary>
/// Producto gestionado por SIGID.
/// </summary>
public class Product
{
    public int Id { get; set; }

    /// <summary>
    /// Código único del producto (Stock Keeping Unit).
    /// </summary>
    public string SKU { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    public int SupplierId { get; set; }

    public Supplier? Supplier { get; set; }

    /// <summary>
    /// Unidad de medida (por ejemplo: UND, KG, LT, CAJA).
    /// </summary>
    public string UnitOfMeasure { get; set; } = string.Empty;

    /// <summary>
    /// Nivel mínimo de existencias (HU-22), en la misma unidad de medida del producto.
    /// Con existencias mayores que cero y menores o iguales a este valor, el stock es bajo.
    /// </summary>
    public int MinimumStock { get; set; }

    /// <summary>
    /// true cuando el administrador estableció el nivel mínimo expresamente.
    /// En false, un mínimo de 0 significa "pendiente de configurar" y no genera alertas de stock bajo.
    /// </summary>
    public bool IsMinimumStockConfigured { get; set; }

    /// <summary>
    /// Umbral de referencia del stock máximo recomendado.
    /// </summary>
    public int MaximumStock { get; set; }

    /// <summary>
    /// Existencias actuales (unidades disponibles). Un producto nuevo empieza en 0
    /// y solo cambia mediante entradas y salidas de inventario.
    /// </summary>
    public int CurrentStock { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<InventoryMovement> Movements { get; set; } = new List<InventoryMovement>();

    /// <summary>
    /// Sin existencias: 0 unidades. Bajo: quedan unidades, pero en el mínimo o por debajo.
    /// </summary>
    /// <summary>
    /// Estado de las existencias con la regla única de SIGID (StockRules).
    /// </summary>
    public StockStatus GetStockStatus() => StockRules.Classify(CurrentStock, MinimumStock, IsMinimumStockConfigured);

    /// <summary>
    /// Estado de unas existencias frente a un mínimo configurado.
    /// </summary>
    public static StockStatus GetStockStatus(int currentStock, int minimumStock)
        => StockRules.Classify(currentStock, minimumStock, isMinimumConfigured: true);
}
