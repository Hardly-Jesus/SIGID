using Microsoft.EntityFrameworkCore;
using SIGID.Application.DTOs.Inventory;
using SIGID.Application.Interfaces.Repositories;
using SIGID.Domain.Entities;

namespace SIGID.Infrastructure.Persistence.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly SigidDbContext _context;

    public ProductRepository(SigidDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<Product?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default)
    {
        var normalized = sku.Trim().ToUpper();

        return await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .FirstOrDefaultAsync(p => p.SKU == normalized, cancellationToken);
    }

    public async Task<bool> ExistsBySkuAsync(string sku, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .AnyAsync(p => p.SKU == sku && (excludeId == null || p.Id != excludeId), cancellationToken);
    }

    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        _context.Products.Add(product);
        await PersistenceErrors.SaveChangesAsync(_context, "No se pudo guardar el producto. Verifique que el SKU no esté repetido.", cancellationToken);
    }

    public async Task UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        // Si la entidad ya viene del contexto (GetByIdAsync), basta con guardar.
        if (_context.Entry(product).State == EntityState.Detached)
            _context.Products.Update(product);

        await PersistenceErrors.SaveChangesAsync(_context, "No se pudo actualizar el producto. Verifique que el SKU no esté repetido.", cancellationToken);
    }

    public async Task<IReadOnlyList<Product>> SearchAsync(string? searchTerm, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return await GetAllAsync(cancellationToken);

        var pattern = SearchPattern.Contains(searchTerm);
        return await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .Where(p => EF.Functions.Like(p.Name, pattern, SearchPattern.Escape)
                     || EF.Functions.Like(p.SKU, pattern, SearchPattern.Escape))
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProductStockLevelDto>> GetStockLevelsAsync(bool includeInactive, string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Products.AsNoTracking();

        if (!includeInactive)
            query = query.Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = SearchPattern.Contains(searchTerm);
            query = query.Where(p => EF.Functions.Like(p.Name, pattern, SearchPattern.Escape)
                                  || EF.Functions.Like(p.SKU, pattern, SearchPattern.Escape));
        }

        // Solo las columnas necesarias para comparar existencias y mínimos.
        return await query
            .OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Select(p => new ProductStockLevelDto
            {
                ProductId = p.Id,
                SKU = p.SKU,
                ProductName = p.Name,
                CategoryName = p.Category!.Name,
                UnitOfMeasure = p.UnitOfMeasure,
                CurrentStock = p.CurrentStock,
                MinimumStock = p.MinimumStock,
                MaximumStock = p.MaximumStock,
                IsMinimumStockConfigured = p.IsMinimumStockConfigured,
                IsActive = p.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ProductStockLevelDto?> GetStockLevelAsync(int productId, CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .AsNoTracking()
            .Where(p => p.Id == productId)
            .Select(p => new ProductStockLevelDto
            {
                ProductId = p.Id,
                SKU = p.SKU,
                ProductName = p.Name,
                CategoryName = p.Category!.Name,
                UnitOfMeasure = p.UnitOfMeasure,
                CurrentStock = p.CurrentStock,
                MinimumStock = p.MinimumStock,
                MaximumStock = p.MaximumStock,
                IsMinimumStockConfigured = p.IsMinimumStockConfigured,
                IsActive = p.IsActive
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> UpdateMinimumStockAsync(int productId, int minimumStock, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
            return false;

        // Solo cambian estas dos columnas: EF Core no envía las existencias ni los demás datos.
        product.MinimumStock = minimumStock;
        product.IsMinimumStockConfigured = true;
        await PersistenceErrors.SaveChangesAsync(_context, "No pudimos guardar el nivel mínimo. Comprueba los datos e inténtalo de nuevo.", cancellationToken);
        return true;
    }

    public async Task<(int Total, int Active)> CountAsync(CancellationToken cancellationToken = default)
    {
        var total = await _context.Products.CountAsync(cancellationToken);
        var active = await _context.Products.CountAsync(p => p.IsActive, cancellationToken);
        return (total, active);
    }
}
