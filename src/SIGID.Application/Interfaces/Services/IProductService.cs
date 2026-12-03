using SIGID.Application.DTOs;
using SIGID.Application.DTOs.Inventory;

namespace SIGID.Application.Interfaces.Services;

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Productos activos, usados para seleccionar productos en entradas y salidas.
    /// </summary>
    Task<IReadOnlyList<ProductDto>> GetActiveAsync(CancellationToken cancellationToken = default);

    Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<int> CreateAsync(ProductDto product, CancellationToken cancellationToken = default);

    Task UpdateAsync(ProductDto product, CancellationToken cancellationToken = default);

    /// <summary>
    /// Productos cuyo nombre o SKU contiene el texto buscado. Sin texto devuelve todos.
    /// </summary>
    Task<IReadOnlyList<ProductDto>> SearchAsync(string? searchTerm, CancellationToken cancellationToken = default);

    /// <summary>
    /// Existencias actuales y nivel mínimo de un producto (HU-22).
    /// </summary>
    Task<ProductStockLevelDto?> GetStockLevelAsync(int productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Existencias y niveles mínimos de varios productos (solo activos, salvo que se pidan los inactivos).
    /// </summary>
    Task<IReadOnlyList<ProductStockLevelDto>> GetStockLevelsAsync(bool includeInactive = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Configura el nivel mínimo de un producto sin tocar sus existencias ni otros datos (HU-22).
    /// Si algo falla, el valor anterior se conserva.
    /// </summary>
    Task<MinimumStockUpdateResultDto> UpdateMinimumStockAsync(int? productId, decimal? minimumStock, CancellationToken cancellationToken = default);
}
