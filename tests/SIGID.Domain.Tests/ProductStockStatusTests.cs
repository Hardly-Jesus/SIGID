using SIGID.Domain.Entities;
using SIGID.Domain.Enums;

namespace SIGID.Domain.Tests;

public class ProductStockStatusTests
{
    [Fact]
    public void ZeroStock_IsOutOfStock()
    {
        var product = new Product { CurrentStock = 0, MinimumStock = 5, IsMinimumStockConfigured = true };
        Assert.Equal(StockStatus.OutOfStock, product.GetStockStatus());
    }

    [Fact]
    public void StockAtMinimum_IsLow()
    {
        Assert.Equal(StockStatus.Low, Product.GetStockStatus(5, 5));
        Assert.Equal(StockStatus.Low, Product.GetStockStatus(1, 5));
    }

    // Corrección 04A: hasta 3 unidades por encima del mínimo el producto está "próximo al mínimo".
    [Theory]
    [InlineData(6, StockStatus.NearMinimum)]
    [InlineData(8, StockStatus.NearMinimum)]
    [InlineData(9, StockStatus.Normal)]
    public void StockAboveMinimum_IsNearMinimumThenNormal(int stock, StockStatus expected)
    {
        Assert.Equal(expected, Product.GetStockStatus(stock, 5));
    }

    [Fact]
    public void PendingMinimum_IsNeutral_UnlessOutOfStock()
    {
        Assert.Equal(StockStatus.PendingConfiguration, new Product { CurrentStock = 4, IsMinimumStockConfigured = false }.GetStockStatus());
        Assert.Equal(StockStatus.OutOfStock, new Product { CurrentStock = 0, IsMinimumStockConfigured = false }.GetStockStatus());
    }

    [Fact]
    public void NewProduct_StartsWithoutStock()
    {
        var product = new Product();
        Assert.Equal(0, product.CurrentStock);
        Assert.True(product.IsActive);
    }
}
