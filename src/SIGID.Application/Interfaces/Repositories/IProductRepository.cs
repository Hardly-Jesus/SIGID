using SIGID.Application.DTOs.Inventory;
using SIGID.Domain.Entities;

namespace SIGID.Application.Interfaces.Repositories;

public interface IProductRepository
{
    /// <summary>
    /// Devuelve todos los productos con su categoría y proveedor.
    /// </summary>
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Product?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si ya existe un producto con el SKU indicado (opcionalmente excluyendo un Id, útil en edición).
    /// </summary>
    Task<bool> ExistsBySkuAsync(string sku, int? excludeId = null, CancellationToken cancellationToken = default);

    Task AddAsync(Product product, CancellationToken cancellationToken = default);

    Task UpdateAsync(Product product, CancellationToken cancellationToken = default);

    /// <summary>
    /// Productos cuyo nombre o SKU contiene el término (sin distinguir mayúsculas en SQL Server).
    /// Sin término devuelve todos.
    /// </summary>
    Task<IReadOnlyList<Product>> SearchAsync(string? searchTerm, CancellationToken cancellationToken = default);

    /// <summary>
    /// Existencias y nivel mínimo de los productos en una sola consulta (HU-22, TASK 22.10).
    /// Por defecto solo los activos; los inactivos conservan su configuración y pueden incluirse.
    /// </summary>
    Task<IReadOnlyList<ProductStockLevelDto>> GetStockLevelsAsync(bool includeInactive, string? searchTerm = null, CancellationToken cancellationToken = default);

    Task<ProductStockLevelDto?> GetStockLevelAsync(int productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda solo el nivel mínimo del producto y lo marca como configurado.
    /// No modifica existencias ni otros datos. Devuelve false si el producto no existe.
    /// </summary>
    Task<bool> UpdateMinimumStockAsync(int productId, int minimumStock, CancellationToken cancellationToken = default);

    /// <summary>
    /// Total de productos registrados y cuántos están activos (calculado en la base de datos).
    /// </summary>
    Task<(int Total, int Active)> CountAsync(CancellationToken cancellationToken = default);
}
