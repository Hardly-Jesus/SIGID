using SIGID.Domain.Enums;
using SIGID.Application.DTOs;
using SIGID.Application.DTOs.Inventory;
using SIGID.Application.DTOs.Sales;
using SIGID.Application.Exceptions;
using SIGID.Application.Services.Inventory;
using SIGID.Application.Tests.Fakes;

namespace SIGID.Application.Tests;

// HU-22: niveles mínimos (TASK 22.6, 22.7, 22.10 y 22.11)
public class MinimumStockTests
{
    private readonly Sprint5Context _ctx = new();

    [Theory]
    [InlineData(0, 5, true, StockStatus.OutOfStock)]
    [InlineData(3, 5, true, StockStatus.Low)]
    [InlineData(5, 5, true, StockStatus.Low)]        // igual al mínimo: bajo
    [InlineData(1, 5, true, StockStatus.Low)]
    [InlineData(6, 5, true, StockStatus.NearMinimum)]  // corrección 04A: M < S ≤ M + 3
    [InlineData(8, 5, true, StockStatus.NearMinimum)]
    [InlineData(9, 5, true, StockStatus.Normal)]       // sin alerta
    [InlineData(3, 0, true, StockStatus.NearMinimum)]  // mínimo 0 expreso: 1 a 3 unidades = próximo al mínimo
    [InlineData(4, 0, true, StockStatus.Normal)]
    [InlineData(0, 0, true, StockStatus.OutOfStock)]      // agotado aunque el mínimo sea 0
    [InlineData(4, 0, false, StockStatus.PendingConfiguration)]
    [InlineData(0, 0, false, StockStatus.OutOfStock)]
    [InlineData(-1, 5, true, StockStatus.InvalidData)]
    [InlineData(5, -1, true, StockStatus.InvalidData)]
    public void Classify_FollowsTheRulesOfHu22(int stock, int minimum, bool configured, StockStatus expected)
    {
        Assert.Equal(expected, StockLevelRules.Classify(stock, minimum, configured));
    }

    [Fact]
    public async Task UpdateMinimum_SavesOnlyTheMinimum_AndConfirms()
    {
        var p = _ctx.Product("A", stock: 8, minimum: 0, configured: false);
        var other = _ctx.Product("B", stock: 3, minimum: 4);
        var movements = _ctx.Db.Movements.Count;

        var result = await _ctx.ProductService.UpdateMinimumStockAsync(p.Id, 5);

        Assert.True(result.IsSuccessful);
        Assert.Equal("El nivel mínimo se guardó correctamente.", result.Message);
        Assert.Equal(5, p.MinimumStock);
        Assert.True(p.IsMinimumStockConfigured);
        Assert.Equal(8, p.CurrentStock);                    // las existencias no cambian
        Assert.Equal(movements, _ctx.Db.Movements.Count);   // no se registran movimientos
        Assert.Empty(_ctx.Db.Sales);
        Assert.Equal(4, other.MinimumStock);                // otro producto no se modifica
        Assert.Equal(5, result.StockLevel!.MinimumStock);
        Assert.Equal(0, result.PreviousMinimumStock);
    }

    [Fact]
    public async Task UpdateMinimum_Zero_IsValid_AndMarksAsConfigured()
    {
        var p = _ctx.Product("A", stock: 8, minimum: 0, configured: false);

        var result = await _ctx.ProductService.UpdateMinimumStockAsync(p.Id, 0);

        Assert.True(result.IsSuccessful);
        Assert.True(p.IsMinimumStockConfigured);
        Assert.Equal(StockStatus.Normal, StockLevelRules.Classify(result.StockLevel!));   // 8 > 0 + 3
    }

    [Theory]
    [InlineData(-1, "no puede ser negativo")]
    [InlineData(2.5, "unidades completas")]
    [InlineData(1000001, "1.000.000")]
    [InlineData(150, "stock máximo")]
    public async Task UpdateMinimum_InvalidValues_KeepPreviousValue(double value, string expected)
    {
        var p = _ctx.Product("A", stock: 8, minimum: 3, maximum: 100);

        var result = await _ctx.ProductService.UpdateMinimumStockAsync(p.Id, (decimal)value);

        Assert.False(result.IsSuccessful);
        Assert.Contains(expected, result.Message);
        Assert.Equal(3, p.MinimumStock);
        Assert.Equal(3, result.StockLevel!.MinimumStock);
    }

    [Fact]
    public async Task UpdateMinimum_DecimalsInMeasuredUnits_ExplainsWholeQuantities()
    {
        var p = _ctx.Product("K", stock: 8, minimum: 3, unit: "KG");

        var result = await _ctx.ProductService.UpdateMinimumStockAsync(p.Id, 1.5m);

        Assert.False(result.IsSuccessful);
        Assert.Contains("cantidades enteras de KG", result.Message);
    }

    [Fact]
    public async Task UpdateMinimum_NullValue_MissingProduct_AndMissingId_AreRejected()
    {
        var p = _ctx.Product("A", stock: 8, minimum: 3);

        Assert.Contains("Indica el nivel mínimo", (await _ctx.ProductService.UpdateMinimumStockAsync(p.Id, null)).Message);
        var missing = await _ctx.ProductService.UpdateMinimumStockAsync(9999, 3);
        Assert.False(missing.IsSuccessful);
        Assert.Null(missing.StockLevel);
        Assert.Contains("no existe", missing.Message);
        Assert.Contains("Selecciona un producto", (await _ctx.ProductService.UpdateMinimumStockAsync(null, 3)).Message);
    }

    [Fact]
    public async Task UpdateMinimum_DatabaseError_KeepsPreviousValue()
    {
        var p = _ctx.Product("A", stock: 8, minimum: 3);
        _ctx.Products.FailOnMinimumUpdate = true;

        var result = await _ctx.ProductService.UpdateMinimumStockAsync(p.Id, 7);

        Assert.False(result.IsSuccessful);
        Assert.Equal("No pudimos guardar el cambio. Comprueba los datos e inténtalo de nuevo.", result.Message);
        Assert.Equal(3, p.MinimumStock);
    }

    [Fact]
    public async Task InactiveProducts_KeepTheirMinimum_AndCanBeQueried()
    {
        var p = _ctx.Product("A", stock: 2, minimum: 6, active: false);

        var result = await _ctx.ProductService.UpdateMinimumStockAsync(p.Id, 4);
        var activeOnly = await _ctx.ProductService.GetStockLevelsAsync();
        var all = await _ctx.ProductService.GetStockLevelsAsync(includeInactive: true);

        Assert.True(result.IsSuccessful);
        Assert.Equal(4, p.MinimumStock);
        Assert.False(p.IsActive);
        Assert.DoesNotContain(activeOnly, l => l.ProductId == p.Id);
        Assert.Equal(4, Assert.Single(all, l => l.ProductId == p.Id).MinimumStock);
    }

    [Fact]
    public async Task CreateAndEdit_ConfigureTheMinimum_AndRejectNegativeValues()
    {
        var dto = new ProductDto { SKU = "N-1", Name = "Nuevo", CategoryId = _ctx.Category.Id, SupplierId = _ctx.Supplier.Id, UnitOfMeasure = "UND", MinimumStock = 0, MaximumStock = 10 };
        var id = await _ctx.ProductService.CreateAsync(dto);
        var created = _ctx.Db.Products.Single(p => p.Id == id);
        Assert.True(created.IsMinimumStockConfigured);
        Assert.Equal(0, created.CurrentStock);

        var legacy = _ctx.Product("OLD", stock: 4, minimum: 0, configured: false);
        var edit = Services.Products.ProductService.MapToDto(legacy);
        edit.Name = "Nombre nuevo";
        await _ctx.ProductService.UpdateAsync(edit);
        Assert.True(legacy.IsMinimumStockConfigured);
        Assert.Equal(4, legacy.CurrentStock);

        dto.SKU = "N-2";
        dto.MinimumStock = -1;
        var ex = await Assert.ThrowsAsync<BusinessException>(() => _ctx.ProductService.CreateAsync(dto));
        Assert.Contains("no puede ser negativo", ex.Message);
    }

    [Fact]
    public async Task StockLevel_ReturnsStockAndMinimumTogether()
    {
        var p = _ctx.Product("A", stock: 8, minimum: 5);

        var level = await _ctx.ProductService.GetStockLevelAsync(p.Id);

        Assert.Equal(8, level!.CurrentStock);
        Assert.Equal(5, level.MinimumStock);
        Assert.True(level.IsMinimumStockConfigured);
        Assert.Equal("UND", level.UnitOfMeasure);
    }
}

// HU-23: alertas de existencias bajas o agotadas (TASK 23.2 a 23.12)
public class InventoryAlertServiceTests
{
    private readonly Sprint5Context _ctx = new();

    private Task<InventoryAlertResultDto> Alerts(InventoryAlertType? type = null, string? search = null, bool inactive = false)
        => _ctx.AlertService.GetAlertsAsync(new InventoryAlertFilterDto { AlertType = type, SearchTerm = search, IncludeInactive = inactive });

    private void Seed()
    {
        _ctx.Product("OUT-B", stock: 0, minimum: 5);                    // agotado
        _ctx.Product("OUT-A", stock: 0, minimum: 2);                    // agotado
        _ctx.Product("LOW-1", stock: 4, minimum: 5);                    // 80 % del mínimo
        _ctx.Product("LOW-2", stock: 1, minimum: 5);                    // 20 %: más urgente
        _ctx.Product("EQ", stock: 5, minimum: 5);                       // igual al mínimo: bajo
        _ctx.Product("OK", stock: 50, minimum: 5);                      // suficiente
        _ctx.Product("ZERO-MIN", stock: 3, minimum: 0, configured: true); // mínimo 0 y 3 unidades: próximo al mínimo
        _ctx.Product("ZERO-OK", stock: 9, minimum: 0, configured: true);  // mínimo 0 y más de 3 unidades: sin alerta
        _ctx.Product("PEND", stock: 7, minimum: 0, configured: false);  // pendiente: sin alerta
        _ctx.Product("INA", stock: 0, minimum: 5, active: false);       // inactivo
    }

    [Fact]
    public async Task Alerts_AreClassified_Counted_AndOrderedByPriority()
    {
        Seed();

        var r = await Alerts();

        Assert.True(r.IsSuccessful);
        Assert.Equal(2, r.Summary.OutOfStockCount);
        Assert.Equal(3, r.Summary.LowStockCount);
        Assert.Equal(1, r.Summary.NearMinimumCount);
        Assert.Equal(6, r.Summary.TotalAlerts);
        Assert.Equal(1, r.Summary.PendingConfigurationCount);
        Assert.Equal(r.Summary.TotalAlerts, r.Alerts.Count);           // indicadores = alertas mostradas
        Assert.Equal(r.Alerts.Count, r.Alerts.Select(a => a.ProductId).Distinct().Count()); // sin duplicados
        // Rojo, naranja y amarillo; dentro de cada grupo, el que más lejos está del mínimo primero.
        Assert.Equal(new[] { "OUT-B", "OUT-A", "LOW-2", "LOW-1", "EQ", "ZERO-MIN" }, r.Alerts.Select(a => a.SKU));
        Assert.All(r.Alerts.Take(2), a => Assert.Equal(1, a.Priority));
        Assert.Equal(3, r.Alerts[^1].Priority);
        Assert.DoesNotContain(r.Alerts, a => a.SKU is "OK" or "ZERO-OK" or "PEND" or "INA");
        Assert.Equal("PEND", Assert.Single(r.PendingConfiguration).SKU);
        var low = r.Alerts.First(a => a.SKU == "LOW-2");
        Assert.Equal(1, low.CurrentStock);
        Assert.Equal(5, low.MinimumStock);
        Assert.Equal("UND", low.UnitOfMeasure);
    }

    [Fact]
    public async Task Filters_ByType_Search_AndInactive()
    {
        Seed();

        Assert.All((await Alerts(InventoryAlertType.OutOfStock)).Alerts, a => Assert.Equal(InventoryAlertType.OutOfStock, a.AlertType));
        Assert.Equal(3, (await Alerts(InventoryAlertType.LowStock)).Alerts.Count);
        Assert.Equal("ZERO-MIN", Assert.Single((await Alerts(InventoryAlertType.NearMinimum)).Alerts).SKU);
        Assert.Equal(new[] { "LOW-2", "LOW-1" }, (await Alerts(search: "low")).Alerts.Select(a => a.SKU)); // sin distinguir mayúsculas
        Assert.Empty((await Alerts(search: "no-existe")).Alerts);

        var withInactive = await Alerts(inactive: true);
        var inactive = Assert.Single(withInactive.Alerts, a => !a.IsActive);
        Assert.Equal("INA", inactive.SKU);
        Assert.Equal(1, withInactive.Summary.InactiveAlertCount);
        Assert.Equal(6, withInactive.Summary.TotalAlerts);              // los inactivos no suman a los indicadores operativos
    }

    [Fact]
    public async Task NoAlerts_InvalidFilter_AndDataErrors_AreReported()
    {
        _ctx.Product("OK", stock: 50, minimum: 5);
        var empty = await Alerts();
        Assert.True(empty.IsSuccessful);
        Assert.Empty(empty.Alerts);
        Assert.Equal(0, empty.Summary.TotalAlerts);

        var invalid = await Alerts((InventoryAlertType)99);
        Assert.False(invalid.IsSuccessful);
        Assert.Contains("tipo de alerta válido", invalid.ErrorMessage);

        _ctx.Products.FailOnStockLevels = true;
        var failed = await Alerts();
        Assert.False(failed.IsSuccessful);
        Assert.Equal(InventoryAlertService.QueryErrorMessage, failed.ErrorMessage);
    }

    [Fact]
    public async Task Alerts_FollowEntries_Exits_Sales_AndMinimumChanges()
    {
        var ctx = new Sprint5Context(DateTime.Now);
        var p = ctx.Product("A", stock: 20, minimum: 10);
        async Task<InventoryAlertType?> State() => (await ctx.AlertService.GetAlertsAsync(new InventoryAlertFilterDto())).Alerts.FirstOrDefault(a => a.ProductId == p.Id)?.AlertType;
        var when = DateTime.Now.AddMinutes(-1);

        Assert.Null(await State());                                                      // 20 > 13: sin alerta
        await ctx.InventoryService.RegisterExitAsync(new RegisterMovementDto { ProductId = p.Id, Quantity = 8, Date = when });
        Assert.Equal(InventoryAlertType.NearMinimum, await State());                     // 12: próximo al mínimo
        await ctx.SaleService.RegisterAsync(new RegisterSaleDto { RequestId = Guid.NewGuid(), Details = { new RegisterSaleDetailDto { ProductId = p.Id, Quantity = 4 } } });
        Assert.Equal(InventoryAlertType.LowStock, await State());                        // 8: existencias bajas (venta)
        await ctx.InventoryService.RegisterExitAsync(new RegisterMovementDto { ProductId = p.Id, Quantity = 8, Date = when });
        Assert.Equal(InventoryAlertType.OutOfStock, await State());                      // 0: agotado
        await ctx.InventoryService.RegisterEntryAsync(new RegisterMovementDto { ProductId = p.Id, Quantity = 30, Date = when });
        Assert.Null(await State());                                                      // la alerta desaparece
        await ctx.ProductService.UpdateMinimumStockAsync(p.Id, 30);
        Assert.Equal(InventoryAlertType.LowStock, await State());                        // nuevo mínimo: se recalcula
        await ctx.ProductService.UpdateMinimumStockAsync(p.Id, 28);
        Assert.Equal(InventoryAlertType.NearMinimum, await State());                     // 30 ≤ 28 + 3
        p.IsActive = false;
        Assert.Null(await State());                                                      // inactivo: fuera de las alertas
    }

    [Fact]
    public async Task Querying_DoesNotModifyAnything()
    {
        Seed();
        var before = _ctx.Snapshot();

        await Alerts();
        await Alerts(inactive: true);

        Assert.Equal(before, _ctx.Snapshot());
    }
}
