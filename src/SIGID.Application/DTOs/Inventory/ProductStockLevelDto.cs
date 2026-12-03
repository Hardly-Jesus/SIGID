namespace SIGID.Application.DTOs.Inventory;

/// <summary>
/// Existencias actuales y nivel mínimo de un producto, obtenidos en una sola consulta (HU-22, TASK 22.10).
/// Lo usan las alertas (HU-23), las recomendaciones (HU-24) y el dashboard (EP-07).
/// </summary>
public class ProductStockLevelDto
{
    public int ProductId { get; set; }

    public string SKU { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string? CategoryName { get; set; }

    public string UnitOfMeasure { get; set; } = string.Empty;

    public int CurrentStock { get; set; }

    public int MinimumStock { get; set; }

    public int MaximumStock { get; set; }

    public bool IsMinimumStockConfigured { get; set; }

    public bool IsActive { get; set; }
}

/// <summary>
/// Resultado de configurar el nivel mínimo de un producto.
/// </summary>
public class MinimumStockUpdateResultDto
{
    public bool IsSuccessful { get; set; }

    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Configuración guardada (o la anterior, si la operación no se completó).
    /// </summary>
    public ProductStockLevelDto? StockLevel { get; set; }

    public int? PreviousMinimumStock { get; set; }
}
