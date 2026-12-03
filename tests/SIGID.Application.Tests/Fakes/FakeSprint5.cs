using SIGID.Application.DTOs.Inventory;
using SIGID.Application.DTOs.Reports;
using SIGID.Application.Exceptions;
using SIGID.Domain.Entities;
using SIGID.Domain.Enums;

namespace SIGID.Application.Tests.Fakes;

// Métodos del Sprint 5 en los repositorios en memoria: misma semántica que las consultas de EF Core.

public partial class FakeProductRepository
{
    /// <summary>
    /// Simula un error de la base de datos al guardar el nivel mínimo.
    /// </summary>
    public bool FailOnMinimumUpdate { get; set; }

    /// <summary>
    /// Simula un error al consultar existencias y mínimos.
    /// </summary>
    public bool FailOnStockLevels { get; set; }

    public int StockLevelQueries { get; private set; }

    public Task<IReadOnlyList<Product>> SearchAsync(string? searchTerm, CancellationToken cancellationToken = default)
    {
        lock (_db.Sync)
        {
            foreach (var p in _db.Products) _db.FillNavigation(p);
            IReadOnlyList<Product> result = _db.Products
                .Where(p => Matches(p, searchTerm))
                .OrderBy(p => p.Name).ToList();
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<ProductStockLevelDto>> GetStockLevelsAsync(bool includeInactive, string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        if (FailOnStockLevels)
            throw new InvalidOperationException("Base de datos no disponible");

        lock (_db.Sync)
        {
            StockLevelQueries++;
            IReadOnlyList<ProductStockLevelDto> result = _db.Products
                .Where(p => includeInactive || p.IsActive)
                .Where(p => Matches(p, searchTerm))
                .OrderBy(p => p.Name).ThenBy(p => p.Id)
                .Select(ToLevel)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task<ProductStockLevelDto?> GetStockLevelAsync(int productId, CancellationToken cancellationToken = default)
    {
        lock (_db.Sync)
        {
            var product = _db.Products.FirstOrDefault(p => p.Id == productId);
            return Task.FromResult(product is null ? null : ToLevel(product));
        }
    }

    public Task<bool> UpdateMinimumStockAsync(int productId, int minimumStock, CancellationToken cancellationToken = default)
    {
        if (FailOnMinimumUpdate)
            throw new BusinessException("No pudimos guardar el nivel mínimo.");

        lock (_db.Sync)
        {
            var product = _db.Products.FirstOrDefault(p => p.Id == productId);
            if (product is null)
                return Task.FromResult(false);

            product.MinimumStock = minimumStock;
            product.IsMinimumStockConfigured = true;
            return Task.FromResult(true);
        }
    }

    public Task<(int Total, int Active)> CountAsync(CancellationToken cancellationToken = default)
    {
        lock (_db.Sync)
            return Task.FromResult((_db.Products.Count, _db.Products.Count(p => p.IsActive)));
    }

    private static bool Matches(Product p, string? term)
        => string.IsNullOrWhiteSpace(term)
           || p.Name.Contains(term.Trim(), StringComparison.OrdinalIgnoreCase)
           || p.SKU.Contains(term.Trim(), StringComparison.OrdinalIgnoreCase);

    private ProductStockLevelDto ToLevel(Product p) => new()
    {
        ProductId = p.Id,
        SKU = p.SKU,
        ProductName = p.Name,
        CategoryName = _db.Categories.FirstOrDefault(c => c.Id == p.CategoryId)?.Name,
        UnitOfMeasure = p.UnitOfMeasure,
        CurrentStock = p.CurrentStock,
        MinimumStock = p.MinimumStock,
        MaximumStock = p.MaximumStock,
        IsMinimumStockConfigured = p.IsMinimumStockConfigured,
        IsActive = p.IsActive
    };
}

public partial class FakeCategoryRepository
{
    public Task<IReadOnlyList<Category>> SearchAsync(string searchTerm, CancellationToken cancellationToken = default)
    {
        lock (_db.Sync)
        {
            var term = searchTerm.Trim();
            IReadOnlyList<Category> result = _db.Categories
                .Where(c => c.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                         || (c.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .OrderBy(c => c.Name).ToList();
            return Task.FromResult(result);
        }
    }
}

public partial class FakeSupplierRepository
{
    public Task<IReadOnlyList<Supplier>> SearchAsync(string searchTerm, CancellationToken cancellationToken = default)
    {
        lock (_db.Sync)
        {
            var term = searchTerm.Trim();
            bool Has(string? value) => value?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false;
            IReadOnlyList<Supplier> result = _db.Suppliers
                .Where(s => Has(s.Name) || Has(s.Identification) || Has(s.Email) || Has(s.Phone))
                .OrderBy(s => s.Name).ToList();
            return Task.FromResult(result);
        }
    }
}

public partial class FakeSaleRepository
{
    private IEnumerable<Sale> InPeriod(DateTime fromDate, DateTime toDateExclusive, int? productId)
        => _db.Sales.Where(s => s.Date >= fromDate && s.Date < toDateExclusive && (productId == null || s.Details.Any(d => d.ProductId == productId)));

    public Task<int> CountInPeriodAsync(DateTime fromDate, DateTime toDateExclusive, int? productId = null, CancellationToken cancellationToken = default)
    {
        lock (_db.Sync)
            return Task.FromResult(InPeriod(fromDate, toDateExclusive, productId).Count());
    }

    public Task<IReadOnlyList<DateTime>> GetDatesInPeriodAsync(DateTime fromDate, DateTime toDateExclusive, int? productId = null, CancellationToken cancellationToken = default)
    {
        lock (_db.Sync)
        {
            IReadOnlyList<DateTime> result = InPeriod(fromDate, toDateExclusive, productId).Select(s => s.Date).ToList();
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<ProductSoldQuantityDto>> GetSoldQuantitiesByProductAsync(DateTime fromDate, DateTime toDateExclusive, int? productId = null, CancellationToken cancellationToken = default)
    {
        lock (_db.Sync)
        {
            IReadOnlyList<ProductSoldQuantityDto> result = _db.Sales
                .Where(s => s.Date >= fromDate && s.Date < toDateExclusive)
                .SelectMany(s => s.Details.Where(d => productId == null || d.ProductId == productId).Select(d => (Sale: s, Detail: d)))
                .GroupBy(x => x.Detail.ProductId)
                .Select(g =>
                {
                    var p = _db.Products.First(x => x.Id == g.Key);
                    return new ProductSoldQuantityDto
                    {
                        ProductId = g.Key, SKU = p.SKU, ProductName = p.Name, UnitOfMeasure = p.UnitOfMeasure, IsActive = p.IsActive,
                        Quantity = g.Sum(x => x.Detail.Quantity), SalesCount = g.Select(x => x.Sale.Id).Distinct().Count()
                    };
                })
                .ToList();
            return Task.FromResult(result);
        }
    }
}

public partial class FakeInventoryMovementRepository
{
    public Task<MovementCountsDto> CountByTypeAsync(int? productId, DateTime fromDate, DateTime toDateExclusive, CancellationToken cancellationToken = default)
    {
        lock (_db.Sync)
        {
            var items = _db.Movements.Where(m => m.Date >= fromDate && m.Date < toDateExclusive && (productId == null || m.ProductId == productId)).ToList();
            return Task.FromResult(new MovementCountsDto
            {
                Entries = items.Count(m => m.MovementType == MovementType.Entry),
                Exits = items.Count(m => m.MovementType == MovementType.Exit),
                ExitsFromSales = items.Count(m => m.MovementType == MovementType.Exit && m.SaleId != null)
            });
        }
    }

    public Task<IReadOnlyList<ProductMovementTotalsDto>> GetTotalsByProductAsync(int? productId, MovementType? movementType, DateTime fromDate, DateTime toDateExclusive, CancellationToken cancellationToken = default)
    {
        lock (_db.Sync)
        {
            IReadOnlyList<ProductMovementTotalsDto> result = _db.Movements
                .Where(m => m.Date >= fromDate && m.Date < toDateExclusive)
                .Where(m => productId == null || m.ProductId == productId)
                .Where(m => movementType == null || m.MovementType == movementType)
                .GroupBy(m => m.ProductId)
                .Select(g =>
                {
                    var p = _db.Products.First(x => x.Id == g.Key);
                    var entries = g.Where(m => m.MovementType == MovementType.Entry).ToList();
                    var exits = g.Where(m => m.MovementType == MovementType.Exit).ToList();
                    return new ProductMovementTotalsDto
                    {
                        ProductId = g.Key, SKU = p.SKU, ProductName = p.Name, UnitOfMeasure = p.UnitOfMeasure, IsActive = p.IsActive,
                        EntryCount = entries.Count, EntryQuantity = entries.Sum(m => m.Quantity),
                        ExitCount = exits.Count, ExitQuantity = exits.Sum(m => m.Quantity)
                    };
                })
                .OrderBy(t => t.ProductName).ToList();
            return Task.FromResult(result);
        }
    }
}
