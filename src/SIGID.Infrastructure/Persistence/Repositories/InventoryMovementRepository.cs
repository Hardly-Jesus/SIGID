using Microsoft.EntityFrameworkCore;
using SIGID.Application.DTOs.Reports;
using SIGID.Application.Interfaces.Repositories;
using SIGID.Domain.Entities;
using SIGID.Domain.Enums;

namespace SIGID.Infrastructure.Persistence.Repositories;

public class InventoryMovementRepository : IInventoryMovementRepository
{
    private readonly SigidDbContext _context;

    public InventoryMovementRepository(SigidDbContext context)
    {
        _context = context;
    }

    public async Task<bool> RegisterAsync(InventoryMovement movement, CancellationToken cancellationToken = default)
    {
        // El cambio de existencias y el movimiento se guardan juntos: o se guardan ambos o ninguno.
        // Si ya hay una transacción abierta (por ejemplo, la de una venta), se usa esa misma
        // y quien la abrió decide si confirmar o revertir.
        var ownsTransaction = _context.Database.CurrentTransaction is null;
        await using var transaction = ownsTransaction
            ? await _context.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var quantity = movement.Quantity;
        int rowsUpdated;

        if (movement.MovementType == MovementType.Entry)
        {
            rowsUpdated = await _context.Products
                .Where(p => p.Id == movement.ProductId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.CurrentStock, p => p.CurrentStock + quantity), cancellationToken);
        }
        else
        {
            // La condición CurrentStock >= quantity se evalúa en la misma sentencia UPDATE.
            // SQL Server bloquea la fila, así que dos salidas simultáneas no pueden
            // consumir las mismas existencias.
            rowsUpdated = await _context.Products
                .Where(p => p.Id == movement.ProductId && p.CurrentStock >= quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.CurrentStock, p => p.CurrentStock - quantity), cancellationToken);
        }

        if (rowsUpdated == 0)
        {
            if (transaction is not null)
                await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        movement.StockAfter = await _context.Products
            .Where(p => p.Id == movement.ProductId)
            .Select(p => p.CurrentStock)
            .SingleAsync(cancellationToken);

        _context.InventoryMovements.Add(movement);
        await PersistenceErrors.SaveChangesAsync(_context, "No se pudo registrar el movimiento de inventario.", cancellationToken);

        if (transaction is not null)
            await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<int?> GetCurrentStockAsync(int productId, CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .Where(p => p.Id == productId)
            .Select(p => (int?)p.CurrentStock)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<InventoryMovement>> SearchAsync(
        int? productId = null,
        MovementType? movementType = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        // Más recientes primero; el Id desempata movimientos con la misma fecha.
        return await Filter(productId, movementType, fromDate, toDate)
            .Include(m => m.Product)
            .OrderByDescending(m => m.Date)
            .ThenByDescending(m => m.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<InventoryMovement> Items, int TotalCount)> SearchPageAsync(
        int? productId, MovementType? movementType, DateTime? fromDate, DateTime? toDate,
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = Filter(productId, movementType, fromDate, toDate);
        var total = await query.CountAsync(cancellationToken);

        // Solo se traen las filas de la página pedida (OFFSET/FETCH en SQL Server).
        var items = await query
            .Include(m => m.Product)
            .OrderByDescending(m => m.Date)
            .ThenByDescending(m => m.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<(int Entries, int Exits)> GetQuantityTotalsAsync(
        int? productId, MovementType? movementType, DateTime? fromDate, DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var totals = await Filter(productId, movementType, fromDate, toDate)
            .GroupBy(m => m.MovementType)
            .Select(g => new { Type = g.Key, Quantity = g.Sum(m => m.Quantity) })
            .ToListAsync(cancellationToken);

        return (totals.Where(t => t.Type == MovementType.Entry).Sum(t => t.Quantity),
                totals.Where(t => t.Type == MovementType.Exit).Sum(t => t.Quantity));
    }

    // Filtros comunes del historial (sin cargar productos).
    private IQueryable<InventoryMovement> Filter(int? productId, MovementType? movementType, DateTime? fromDate, DateTime? toDate)
    {
        var query = _context.InventoryMovements.AsNoTracking();

        if (productId.HasValue)
            query = query.Where(m => m.ProductId == productId.Value);

        if (movementType.HasValue)
            query = query.Where(m => m.MovementType == movementType.Value);

        if (fromDate.HasValue)
            query = query.Where(m => m.Date >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(m => m.Date <= toDate.Value);

        return query;
    }

    public Task<IReadOnlyList<InventoryMovement>> GetAllAsync(CancellationToken cancellationToken = default)
        => SearchAsync(cancellationToken: cancellationToken);

    public Task<IReadOnlyList<InventoryMovement>> GetByProductAsync(int productId, CancellationToken cancellationToken = default)
        => SearchAsync(productId: productId, cancellationToken: cancellationToken);

    public Task<IReadOnlyList<InventoryMovement>> GetByTypeAsync(MovementType movementType, CancellationToken cancellationToken = default)
        => SearchAsync(movementType: movementType, cancellationToken: cancellationToken);

    public Task<IReadOnlyList<InventoryMovement>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate, CancellationToken cancellationToken = default)
        => SearchAsync(fromDate: fromDate, toDate: toDate, cancellationToken: cancellationToken);

    public async Task<IReadOnlyList<InventoryMovement>> GetRecentAsync(int count, CancellationToken cancellationToken = default)
    {
        return await _context.InventoryMovements
            .AsNoTracking()
            .Include(m => m.Product)
            .OrderByDescending(m => m.Date)
            .ThenByDescending(m => m.Id)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<MovementCountsDto> CountByTypeAsync(int? productId, DateTime fromDate, DateTime toDateExclusive, CancellationToken cancellationToken = default)
    {
        var query = _context.InventoryMovements.AsNoTracking()
            .Where(m => m.Date >= fromDate && m.Date < toDateExclusive);

        if (productId.HasValue)
            query = query.Where(m => m.ProductId == productId.Value);

        var counts = await query
            .GroupBy(m => new { m.MovementType, FromSale = m.SaleId != null })
            .Select(g => new { g.Key.MovementType, g.Key.FromSale, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return new MovementCountsDto
        {
            Entries = counts.Where(c => c.MovementType == MovementType.Entry).Sum(c => c.Count),
            Exits = counts.Where(c => c.MovementType == MovementType.Exit).Sum(c => c.Count),
            ExitsFromSales = counts.Where(c => c.MovementType == MovementType.Exit && c.FromSale).Sum(c => c.Count)
        };
    }

    public async Task<IReadOnlyList<ProductMovementTotalsDto>> GetTotalsByProductAsync(int? productId, MovementType? movementType, DateTime fromDate, DateTime toDateExclusive, CancellationToken cancellationToken = default)
    {
        var query = _context.InventoryMovements.AsNoTracking()
            .Where(m => m.Date >= fromDate && m.Date < toDateExclusive);

        if (productId.HasValue)
            query = query.Where(m => m.ProductId == productId.Value);

        if (movementType.HasValue)
            query = query.Where(m => m.MovementType == movementType.Value);

        var totals = await query
            .GroupBy(m => new { m.ProductId, m.MovementType })
            .Select(g => new { g.Key.ProductId, g.Key.MovementType, Count = g.Count(), Quantity = g.Sum(m => m.Quantity) })
            .ToListAsync(cancellationToken);

        var ids = totals.Select(t => t.ProductId).Distinct().ToList();
        var products = await _context.Products
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.SKU, p.Name, p.UnitOfMeasure, p.IsActive })
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        return totals
            .Where(t => products.ContainsKey(t.ProductId))
            .GroupBy(t => t.ProductId)
            .Select(g =>
            {
                var p = products[g.Key];
                var entries = g.Where(t => t.MovementType == MovementType.Entry).ToList();
                var exits = g.Where(t => t.MovementType == MovementType.Exit).ToList();
                return new ProductMovementTotalsDto
                {
                    ProductId = g.Key, SKU = p.SKU, ProductName = p.Name, UnitOfMeasure = p.UnitOfMeasure, IsActive = p.IsActive,
                    EntryCount = entries.Sum(t => t.Count), EntryQuantity = entries.Sum(t => t.Quantity),
                    ExitCount = exits.Sum(t => t.Count), ExitQuantity = exits.Sum(t => t.Quantity)
                };
            })
            .OrderBy(t => t.ProductName).ThenBy(t => t.ProductId)
            .ToList();
    }
}
