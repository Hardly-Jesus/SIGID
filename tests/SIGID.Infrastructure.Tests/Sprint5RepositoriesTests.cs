using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SIGID.Domain.Entities;
using SIGID.Domain.Enums;
using SIGID.Infrastructure.Persistence;
using SIGID.Infrastructure.Persistence.Repositories;

namespace SIGID.Infrastructure.Tests;

/// <summary>
/// Consultas del Sprint 5 con EF Core sobre SQLite en memoria (búsquedas, existencias y totales del período).
/// Comprueban que las consultas se traducen y calculan bien; la verificación final debe hacerse en SQL Server.
/// </summary>
public class Sprint5RepositoriesTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly SigidDbContext _context;
    private readonly Category _category;
    private readonly Supplier _supplier;

    public Sprint5RepositoriesTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _context = new SigidDbContext(new DbContextOptionsBuilder<SigidDbContext>().UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();   // base temporal en memoria, solo para esta prueba
        _category = new Category { Name = "Bebidas", Description = "Jugos y aguas", IsActive = true };
        _supplier = new Supplier { Name = "Distribuidora Andes", Identification = "131-55555-1", Email = "ventas@andes.test", Phone = "809-555-0101", IsActive = true };
        _context.AddRange(_category, _supplier);
        _context.SaveChanges();
    }

    private Product AddProduct(string sku, string name, int stock, int minimum, bool configured = true, bool active = true, string unit = "UND")
    {
        var p = new Product
        {
            SKU = sku, Name = name, Category = _category, Supplier = _supplier, UnitOfMeasure = unit,
            CurrentStock = stock, MinimumStock = minimum, MaximumStock = 100, IsMinimumStockConfigured = configured, IsActive = active
        };
        _context.Products.Add(p);
        _context.SaveChanges();
        return p;
    }

    [Fact]
    public async Task ProductSearch_IsPartial_CaseInsensitive_AndEscapesSpecialCharacters()
    {
        AddProduct("BEB-001", "Agua mineral 500 ml", 10, 2);
        AddProduct("BEB-002", "Jugo de mango", 10, 2);
        AddProduct("ALI_100", "Arroz 100% integral", 10, 2);
        var repository = new ProductRepository(_context);

        Assert.Equal(new[] { "Agua mineral 500 ml" }, (await repository.SearchAsync("AGUA")).Select(p => p.Name));
        Assert.Equal(2, (await repository.SearchAsync("beb-")).Count);              // por SKU
        Assert.Equal("ALI_100", Assert.Single(await repository.SearchAsync("100%")).SKU);  // % no es comodín
        Assert.Single(await repository.SearchAsync("_1"));                           // _ no es comodín
        Assert.Empty(await repository.SearchAsync("café"));
        Assert.Equal(3, (await repository.SearchAsync("  ")).Count);                 // vacío = todos
    }

    [Fact]
    public async Task CategoryAndSupplierSearch_UseTheirRealColumns()
    {
        var categories = new CategoryRepository(_context);
        var suppliers = new SupplierRepository(_context);

        Assert.Single(await categories.SearchAsync("jugos"));       // descripción
        Assert.Single(await categories.SearchAsync("BEBI"));
        Assert.Empty(await categories.SearchAsync("limpieza"));
        Assert.Single(await suppliers.SearchAsync("andes"));
        Assert.Single(await suppliers.SearchAsync("55555"));        // RNC
        Assert.Single(await suppliers.SearchAsync("@andes"));       // correo
        Assert.Single(await suppliers.SearchAsync("0101"));         // teléfono
        Assert.Empty(await suppliers.SearchAsync("otro"));
    }

    [Fact]
    public async Task StockLevels_ProjectStockAndMinimum_AndExcludeInactiveByDefault()
    {
        AddProduct("A", "Producto A", 0, 5);
        AddProduct("B", "Producto B", 4, 0, configured: false);
        AddProduct("I", "Producto inactivo", 1, 5, active: false);
        var repository = new ProductRepository(_context);

        var active = await repository.GetStockLevelsAsync(includeInactive: false);
        var all = await repository.GetStockLevelsAsync(includeInactive: true);
        var searched = await repository.GetStockLevelsAsync(includeInactive: true, "inactivo");

        Assert.Equal(new[] { "A", "B" }, active.Select(l => l.SKU));
        Assert.Equal(3, all.Count);
        Assert.False(all.Single(l => l.SKU == "B").IsMinimumStockConfigured);
        Assert.Equal("Bebidas", all[0].CategoryName);
        Assert.Equal("I", Assert.Single(searched).SKU);
    }

    [Fact]
    public async Task UpdateMinimumStock_ChangesOnlyTheMinimum()
    {
        var p = AddProduct("A", "Producto A", 7, 0, configured: false);
        var otherProduct = AddProduct("B", "Producto B", 3, 2);
        var repository = new ProductRepository(_context);

        Assert.True(await repository.UpdateMinimumStockAsync(p.Id, 6));
        Assert.False(await repository.UpdateMinimumStockAsync(9999, 6));

        _context.ChangeTracker.Clear();
        var saved = await _context.Products.AsNoTracking().SingleAsync(x => x.Id == p.Id);
        Assert.Equal(6, saved.MinimumStock);
        Assert.True(saved.IsMinimumStockConfigured);
        Assert.Equal(7, saved.CurrentStock);
        Assert.Equal(2, (await _context.Products.AsNoTracking().SingleAsync(x => x.Id == otherProduct.Id)).MinimumStock);
        Assert.Equal(0, await _context.InventoryMovements.CountAsync());
    }

    [Fact]
    public async Task UpdateMinimumStock_AboveMaximum_IsRejectedByTheDatabase_AndKeepsTheValue()
    {
        var p = AddProduct("A", "Producto A", 7, 3);
        var repository = new ProductRepository(_context);

        await Assert.ThrowsAsync<SIGID.Application.Exceptions.BusinessException>(() => repository.UpdateMinimumStockAsync(p.Id, 500));

        _context.ChangeTracker.Clear();
        Assert.Equal(3, (await _context.Products.AsNoTracking().SingleAsync(x => x.Id == p.Id)).MinimumStock);
    }

    [Fact]
    public async Task PeriodTotals_CountSalesOnce_AndSeparateMovementTypes()
    {
        var a = AddProduct("A", "Producto A", 50, 5);
        var k = AddProduct("K", "Producto K", 50, 5, unit: "KG");
        var from = new DateTime(2026, 11, 1);
        var to = new DateTime(2026, 11, 11);   // exclusivo: incluye todo el 10/11

        var s1 = new Sale { Date = from, RequestId = Guid.NewGuid(), Details = { new SaleDetail { ProductId = a.Id, Quantity = 2 }, new SaleDetail { ProductId = k.Id, Quantity = 1 } } };
        var s2 = new Sale { Date = new DateTime(2026, 11, 10, 23, 59, 0), RequestId = Guid.NewGuid(), Details = { new SaleDetail { ProductId = a.Id, Quantity = 3 } } };
        var outside = new Sale { Date = to, RequestId = Guid.NewGuid(), Details = { new SaleDetail { ProductId = a.Id, Quantity = 90 } } };
        _context.Sales.AddRange(s1, s2, outside);
        _context.SaveChanges();
        _context.InventoryMovements.AddRange(
            new InventoryMovement { ProductId = a.Id, MovementType = MovementType.Entry, Quantity = 10, Date = from.AddHours(1), StockAfter = 60 },
            new InventoryMovement { ProductId = a.Id, MovementType = MovementType.Exit, Quantity = 2, Date = from, StockAfter = 58, SaleId = s1.Id },
            new InventoryMovement { ProductId = k.Id, MovementType = MovementType.Exit, Quantity = 1, Date = from, StockAfter = 49, SaleId = s1.Id },
            new InventoryMovement { ProductId = a.Id, MovementType = MovementType.Entry, Quantity = 5, Date = to, StockAfter = 63 });
        _context.SaveChanges();
        var sales = new SaleRepository(_context);
        var movements = new InventoryMovementRepository(_context);

        Assert.Equal(2, await sales.CountInPeriodAsync(from, to));
        Assert.Equal(2, (await sales.GetDatesInPeriodAsync(from, to)).Count);
        var sold = await sales.GetSoldQuantitiesByProductAsync(from, to);
        Assert.Equal((5, 2), sold.Where(x => x.ProductId == a.Id).Select(x => (x.Quantity, x.SalesCount)).Single());
        Assert.Equal("KG", sold.Single(x => x.ProductId == k.Id).UnitOfMeasure);

        var counts = await movements.CountByTypeAsync(null, from, to);
        Assert.Equal((1, 2, 2), (counts.Entries, counts.Exits, counts.ExitsFromSales));
        Assert.Equal(1, (await movements.CountByTypeAsync(k.Id, from, to)).Exits);

        var totals = await movements.GetTotalsByProductAsync(null, null, from, to);
        var ta = totals.Single(t => t.ProductId == a.Id);
        Assert.Equal((1, 10, 1, 2), (ta.EntryCount, ta.EntryQuantity, ta.ExitCount, ta.ExitQuantity));
        Assert.Single(await movements.GetTotalsByProductAsync(null, MovementType.Entry, from, to));
    }

    // Corrección 05B: el filtro por producto se traduce a SQL y cuenta cada venta una sola vez.
    [Fact]
    public async Task PeriodTotals_FilteredByProduct_CountSalesThatIncludeIt()
    {
        var a = AddProduct("A", "Producto A", 50, 5);
        var k = AddProduct("K", "Producto K", 50, 5, unit: "KG");
        var from = new DateTime(2026, 11, 1);
        var to = new DateTime(2026, 11, 11);
        _context.Sales.AddRange(
            new Sale { Date = from, RequestId = Guid.NewGuid(), Details = { new SaleDetail { ProductId = a.Id, Quantity = 2 }, new SaleDetail { ProductId = k.Id, Quantity = 1 } } },
            new Sale { Date = from.AddDays(2), RequestId = Guid.NewGuid(), Details = { new SaleDetail { ProductId = a.Id, Quantity = 3 } } },
            new Sale { Date = to, RequestId = Guid.NewGuid(), Details = { new SaleDetail { ProductId = k.Id, Quantity = 9 } } });
        _context.SaveChanges();
        var sales = new SaleRepository(_context);

        Assert.Equal(1, await sales.CountInPeriodAsync(from, to, k.Id));
        Assert.Equal(2, await sales.CountInPeriodAsync(from, to, a.Id));
        Assert.Equal(new[] { from }, await sales.GetDatesInPeriodAsync(from, to, k.Id));
        var soldK = Assert.Single(await sales.GetSoldQuantitiesByProductAsync(from, to, k.Id));
        Assert.Equal((k.Id, 1, 1), (soldK.ProductId, soldK.Quantity, soldK.SalesCount));   // sin las unidades de A
        Assert.Equal(0, await sales.CountInPeriodAsync(from, to, 9999));
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
