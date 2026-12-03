using SIGID.Domain.Entities;

namespace SIGID.Application.Tests.Fakes;

/// <summary>
/// "Base de datos" en memoria para probar los servicios sin SQL Server.
/// </summary>
public class InMemoryDatabase
{
    public object Sync { get; } = new();

    /// <summary>
    /// Las transacciones simuladas se ejecutan de a una, para que el rollback de una
    /// no deshaga lo que confirmó otra (en SQL Server cada transacción está aislada).
    /// </summary>
    public SemaphoreSlim TransactionLock { get; } = new(1, 1);

    public List<Category> Categories { get; } = new();

    public List<Supplier> Suppliers { get; } = new();

    public List<Product> Products { get; } = new();

    public List<InventoryMovement> Movements { get; } = new();

    public List<Administrator> Administrators { get; } = new();

    public List<Sale> Sales { get; } = new();

    public List<SyntheticSalesBatch> SyntheticBatches { get; } = new();

    private int _nextId = 1;

    public int NextId() => Interlocked.Increment(ref _nextId);

    /// <summary>
    /// Completa las propiedades de navegación como lo haría Include() en EF Core.
    /// </summary>
    public void FillNavigation(Product product)
    {
        product.Category = Categories.FirstOrDefault(c => c.Id == product.CategoryId);
        product.Supplier = Suppliers.FirstOrDefault(s => s.Id == product.SupplierId);
    }

    // Ayudas para preparar datos en las pruebas
    public Category AddCategory(string name, bool isActive = true)
    {
        var category = new Category { Id = NextId(), Name = name, IsActive = isActive };
        Categories.Add(category);
        return category;
    }

    public Supplier AddSupplier(string name, string? identification = null, bool isActive = true)
    {
        var supplier = new Supplier { Id = NextId(), Name = name, Identification = identification, IsActive = isActive };
        Suppliers.Add(supplier);
        return supplier;
    }

    /// <summary>
    /// minimumConfigured: si es null se aplica la misma regla de la migración del Sprint 5 (mínimo &gt; 0 = configurado).
    /// </summary>
    public Product AddProduct(string sku, Category category, Supplier supplier, int currentStock = 0, int minimumStock = 0, bool isActive = true,
        bool? minimumConfigured = null, string unit = "UND", int? maximumStock = null)
    {
        var product = new Product
        {
            Id = NextId(),
            SKU = sku,
            Name = "Producto " + sku,
            CategoryId = category.Id,
            SupplierId = supplier.Id,
            UnitOfMeasure = unit,
            MinimumStock = minimumStock,
            IsMinimumStockConfigured = minimumConfigured ?? minimumStock > 0,
            MaximumStock = maximumStock ?? Math.Max(minimumStock, 100),
            CurrentStock = currentStock,
            IsActive = isActive
        };
        Products.Add(product);
        FillNavigation(product);
        return product;
    }

    /// <summary>
    /// Registra una venta real de un producto en una fecha.
    /// </summary>
    public Sale AddSale(DateTime date, Product product, int quantity)
    {
        var sale = new Sale { Id = NextId(), Date = date, RequestId = Guid.NewGuid() };
        sale.Details.Add(new SaleDetail { Id = NextId(), SaleId = sale.Id, ProductId = product.Id, Quantity = quantity });
        Sales.Add(sale);
        return sale;
    }
}
