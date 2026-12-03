using SIGID.Application.DTOs;
using SIGID.Application.DTOs.Dashboard;
using SIGID.Application.DTOs.Demand;
using SIGID.Application.DTOs.Inventory;
using SIGID.Application.DTOs.Replenishment;
using SIGID.Application.DTOs.Reports;
using SIGID.Application.DTOs.Sales;
using SIGID.Application.Services.Reports;
using SIGID.Application.Tests.Fakes;
using SIGID.Domain.Entities;
using SIGID.Domain.Enums;

namespace SIGID.Application.Tests;

// HU-25 — TASK 25.14: indicadores generales con datos controlados.
public class DashboardIndicatorsTests
{
    private readonly Sprint5Context _ctx = new();

    private void Movement(Product p, MovementType type, int qty, DateTime date, int? saleId = null)
        => _ctx.Db.Movements.Add(new InventoryMovement { Id = _ctx.Db.NextId(), ProductId = p.Id, MovementType = type, Quantity = qty, Date = date, StockAfter = 0, SaleId = saleId });

    private Sale SaleOf(DateTime date, params (Product P, int Qty)[] lines)
    {
        var sale = new Sale { Id = _ctx.Db.NextId(), Date = date, RequestId = Guid.NewGuid() };
        foreach (var (p, q) in lines)
            sale.Details.Add(new SaleDetail { Id = _ctx.Db.NextId(), SaleId = sale.Id, ProductId = p.Id, Quantity = q });
        _ctx.Db.Sales.Add(sale);
        return sale;
    }

    [Fact]
    public async Task ProductAndInventoryIndicators_UseAlertRules_AndDoNotMixUnits()
    {
        _ctx.Product("A", stock: 0, minimum: 5);
        _ctx.Product("B", stock: 3, minimum: 5);
        _ctx.Product("C", stock: 50, minimum: 5);
        _ctx.Product("K", stock: 12, minimum: 2, unit: "KG");
        _ctx.Product("P", stock: 4, minimum: 0, configured: false);
        _ctx.Product("I", stock: 0, minimum: 5, active: false);

        var s = await _ctx.Dashboard().GetSummaryAsync();

        Assert.Equal(6, s.ProductIndicators.TotalProducts);
        Assert.Equal(5, s.ProductIndicators.ActiveProducts);
        Assert.Equal(1, s.ProductIndicators.InactiveProducts);
        Assert.Equal(s.ProductIndicators.TotalProducts, s.ProductIndicators.ActiveProducts + s.ProductIndicators.InactiveProducts);
        Assert.Equal(1, s.InventoryIndicators.OutOfStockProducts);       // el inactivo agotado no cuenta
        Assert.Equal(1, s.InventoryIndicators.LowStockProducts);
        Assert.Equal(1, s.InventoryIndicators.PendingConfigurationProducts);
        Assert.False(s.InventoryIndicators.HasSingleUnit);
        Assert.Equal(57, s.InventoryIndicators.AvailableStockSummary.Single(u => u.UnitOfMeasure == "UND").Quantity);
        Assert.Equal(12, s.InventoryIndicators.AvailableStockSummary.Single(u => u.UnitOfMeasure == "KG").Quantity);
        Assert.Equal(2, s.ProductsNeedingAttention.Count);
        Assert.Equal("A", s.ProductsNeedingAttention[0].SKU);             // agotados primero
    }

    // Corrección 04A y 03: los cuatro estados del dashboard y el número del menú usan la misma regla que Alertas.
    [Fact]
    public async Task FourStates_AreCountedOnce_AndMatchTheAlertsPage()
    {
        _ctx.Product("OUT", stock: 0, minimum: 5);
        _ctx.Product("LOW", stock: 5, minimum: 5);
        _ctx.Product("NEAR-6", stock: 6, minimum: 5);
        _ctx.Product("NEAR-8", stock: 8, minimum: 5);
        _ctx.Product("OK", stock: 9, minimum: 5);
        _ctx.Product("PEND", stock: 2, minimum: 0, configured: false);
        _ctx.Product("INA", stock: 6, minimum: 5, active: false);

        var s = await _ctx.Dashboard().GetSummaryAsync();
        var alerts = await _ctx.AlertService.GetAlertsAsync(new InventoryAlertFilterDto());
        var i = s.InventoryIndicators;

        Assert.Equal((1, 1, 2, 1, 1), (i.OutOfStockProducts, i.LowStockProducts, i.NearMinimumProducts, i.NoAlertProducts, i.PendingConfigurationProducts));
        Assert.Equal(s.ProductIndicators.ActiveProducts, i.OutOfStockProducts + i.LowStockProducts + i.NearMinimumProducts + i.NoAlertProducts + i.PendingConfigurationProducts);
        Assert.Equal(4, alerts.Summary.TotalAlerts);
        Assert.Equal(alerts.Summary.TotalAlerts, i.OutOfStockProducts + i.LowStockProducts + i.NearMinimumProducts);   // número del menú
        Assert.Equal(new[] { "OUT", "LOW", "NEAR-6", "NEAR-8" }, s.ProductsNeedingAttention.Select(p => p.SKU));       // rojo, naranja, amarillo
    }

    [Fact]
    public async Task EmptyInventory_ShowsZeros()
    {
        var s = await _ctx.Dashboard().GetSummaryAsync();

        Assert.Equal(0, s.ProductIndicators.TotalProducts);
        Assert.Equal(0, s.SalesIndicators.TotalSales);
        Assert.Empty(s.SalesIndicators.UnitsSold);
        Assert.Equal(0, s.MovementIndicators.TotalEntries);
        Assert.Null(s.PeriodErrorMessage);
        Assert.True(s.IsDefaultPeriod);
        Assert.Equal(_ctx.Today.AddDays(-29), s.StartDate);
        Assert.Equal(_ctx.Today, s.EndDate);
    }

    [Fact]
    public async Task SalesAndMovements_OfThePeriod_AreCountedOnce_IncludingTheLastDay()
    {
        var a = _ctx.Product("A", stock: 50, minimum: 5);
        var b = _ctx.Product("B", stock: 50, minimum: 5);
        var k = _ctx.Product("K", stock: 50, minimum: 5, unit: "KG");
        var end = _ctx.Today.AddDays(-1);
        var start = end.AddDays(-9);

        var s1 = SaleOf(start, (a, 2), (b, 1));                          // primer día, dos detalles: una venta
        SaleOf(end.AddHours(23).AddMinutes(59), (a, 5));                 // último día a las 23:59
        SaleOf(end.AddDays(1).AddMinutes(1), (a, 100));                  // fuera del período
        SaleOf(start.AddMinutes(-1), (a, 100));                          // fuera del período
        SaleOf(start.AddDays(3), (k, 4));
        Movement(a, MovementType.Entry, 20, start.AddHours(8));
        Movement(a, MovementType.Exit, 2, start.AddHours(9), s1.Id);
        Movement(b, MovementType.Exit, 1, end.AddHours(20));
        Movement(a, MovementType.Entry, 9, end.AddDays(1).AddHours(1));  // fuera

        var s = await _ctx.Dashboard().GetSummaryAsync(new DashboardFilterDto { StartDate = start, EndDate = end });

        Assert.Equal(3, s.SalesIndicators.TotalSales);
        Assert.Equal(8, s.SalesIndicators.UnitsSold.Single(u => u.UnitOfMeasure == "UND").Quantity);
        Assert.Equal(4, s.SalesIndicators.UnitsSold.Single(u => u.UnitOfMeasure == "KG").Quantity);
        var und = s.SalesIndicators.TopSellingProducts.Single(g => g.UnitOfMeasure == "UND");
        Assert.Equal(new[] { "A", "B" }, und.Products.Select(p => p.SKU));  // solo se comparan productos de la misma unidad
        Assert.Equal(2, und.Products[0].SalesCount);
        Assert.Equal(1, s.MovementIndicators.TotalEntries);
        Assert.Equal(2, s.MovementIndicators.TotalExits);
        Assert.Equal(1, s.MovementIndicators.ExitsFromSales);
    }

    [Fact]
    public async Task SyntheticData_IsNotCountedAsSales()
    {
        var a = _ctx.Product("A", stock: 50, minimum: 5);
        var batch = new SyntheticSalesBatch { Id = _ctx.Db.NextId(), StartDate = _ctx.Today.AddDays(-20), EndDate = _ctx.Today.AddDays(-1), ProductIds = a.Id.ToString(), ParametersKey = "x" };
        batch.Records.Add(new SyntheticSalesRecord { ProductId = a.Id, Date = _ctx.Today.AddDays(-3), Quantity = 40 });
        _ctx.Db.SyntheticBatches.Add(batch);

        var s = await _ctx.Dashboard().GetSummaryAsync();

        Assert.Equal(0, s.SalesIndicators.TotalSales);
        Assert.Empty(s.SalesIndicators.TopSellingProducts);
    }

    [Theory]
    [InlineData(10, 5, "posterior a la final")]
    [InlineData(-5, 3, "posterior a hoy")]
    public async Task InvalidPeriod_KeepsGlobalIndicators(int startDaysAgo, int endDaysAgo, string expected)
    {
        _ctx.Product("A", stock: 0, minimum: 5);

        var s = await _ctx.Dashboard().GetSummaryAsync(new DashboardFilterDto { StartDate = _ctx.Today.AddDays(-endDaysAgo), EndDate = _ctx.Today.AddDays(-startDaysAgo) });

        Assert.Contains(expected, s.PeriodErrorMessage);
        Assert.Equal(1, s.ProductIndicators.TotalProducts);
        Assert.Equal(1, s.InventoryIndicators.OutOfStockProducts);
    }

    [Fact]
    public async Task Indicators_Reflect_NewSales_MinimumChanges_AndDeactivation()
    {
        var ctx = new Sprint5Context(DateTime.Now);
        var p = ctx.Product("A", stock: 10, minimum: 2);
        var dashboard = ctx.Dashboard();

        Assert.Equal(0, (await dashboard.GetSummaryAsync()).SalesIndicators.TotalSales);
        await ctx.SaleService.RegisterAsync(new RegisterSaleDto { RequestId = Guid.NewGuid(), Details = { new RegisterSaleDetailDto { ProductId = p.Id, Quantity = 9 } } });
        var afterSale = await dashboard.GetSummaryAsync();
        Assert.Equal(1, afterSale.SalesIndicators.TotalSales);
        Assert.Equal(1, afterSale.InventoryIndicators.LowStockProducts);
        Assert.Equal(1, afterSale.MovementIndicators.ExitsFromSales);

        await ctx.ProductService.UpdateMinimumStockAsync(p.Id, 0);
        Assert.Equal(0, (await dashboard.GetSummaryAsync()).InventoryIndicators.LowStockProducts);

        p.IsActive = false;
        var afterDeactivation = await dashboard.GetSummaryAsync();
        Assert.Equal(0, afterDeactivation.ProductIndicators.ActiveProducts);
        Assert.Equal(1, afterDeactivation.ProductIndicators.InactiveProducts);
    }

    [Fact]
    public async Task Summary_DoesNotModifyData()
    {
        var a = _ctx.Product("A", stock: 3, minimum: 5);
        SaleOf(_ctx.Today.AddDays(-2), (a, 2));
        var before = _ctx.Snapshot();

        await _ctx.Dashboard().GetSummaryAsync();

        Assert.Equal(before, _ctx.Snapshot());
    }
}

// HU-26 — TASK 26.13: reportes con fechas, cantidades y totales conocidos.
public class ReportServiceTests
{
    private readonly Sprint5Context _ctx = new();
    private readonly DateTime _start;
    private readonly DateTime _end;
    private readonly Product _a;
    private readonly Product _k;
    private readonly Product _inactive;

    public ReportServiceTests()
    {
        _end = _ctx.Today.AddDays(-1);              // miércoles 18/11/2026
        _start = _end.AddDays(-13);                 // jueves 05/11/2026
        _a = _ctx.Product("A", stock: 40, minimum: 5);
        _k = _ctx.Product("K", stock: 40, minimum: 5, unit: "KG");
        _inactive = _ctx.Product("I", stock: 0, minimum: 5, active: false);

        Sale(_start, (_a, 2), (_k, 1));
        Sale(_start.AddDays(1), (_a, 3));
        Sale(_end.AddHours(23).AddMinutes(59), (_inactive, 4));
        Sale(_start.AddMinutes(-1), (_a, 50));       // fuera
        Sale(_end.AddDays(1), (_a, 50));             // fuera (hoy)
        Move(_a, MovementType.Entry, 10, _start.AddHours(7));
        Move(_a, MovementType.Exit, 2, _start.AddHours(8));
        Move(_inactive, MovementType.Exit, 4, _end.AddHours(23));
        Move(_k, MovementType.Entry, 6, _end);
        Move(_a, MovementType.Entry, 99, _end.AddDays(1));   // fuera
    }

    private void Sale(DateTime date, params (Product P, int Qty)[] lines)
    {
        var sale = new Sale { Id = _ctx.Db.NextId(), Date = date, RequestId = Guid.NewGuid() };
        foreach (var (p, q) in lines)
            sale.Details.Add(new SaleDetail { Id = _ctx.Db.NextId(), SaleId = sale.Id, ProductId = p.Id, Quantity = q, Product = p });
        _ctx.Db.Sales.Add(sale);
    }

    private void Move(Product p, MovementType type, int qty, DateTime date)
        => _ctx.Db.Movements.Add(new InventoryMovement { Id = _ctx.Db.NextId(), ProductId = p.Id, Product = p, MovementType = type, Quantity = qty, Date = date, StockAfter = 1 });

    private Task<SalesReportResultDto> SalesReport(SalesGrouping groupBy = SalesGrouping.Day, DateTime? start = null, DateTime? end = null)
        => _ctx.Reports().GetSalesReportAsync(new SalesReportFilterDto { StartDate = start ?? _start, EndDate = end ?? _end, GroupBy = groupBy });

    [Fact]
    public async Task SalesReport_IncludesBothLimits_AndCountsEachSaleOnce()
    {
        var r = await SalesReport();

        Assert.True(r.IsSuccessful, r.ErrorMessage);
        Assert.Equal(3, r.Summary.TotalSales);
        Assert.Equal(3, r.Sales.Count);
        Assert.Equal(3, r.TotalCount);
        Assert.True(r.Sales[0].SaleDate > r.Sales[^1].SaleDate);       // más recientes primero
        Assert.Equal(9, r.Summary.UnitsSold.Single(u => u.UnitOfMeasure == "UND").Quantity);
        Assert.Equal(1, r.Summary.UnitsSold.Single(u => u.UnitOfMeasure == "KG").Quantity);
        Assert.Contains(r.Sales, s => s.Items.Any(i => i.ProductId == _inactive.Id)); // productos inactivos conservan su historial
        Assert.Equal(2, r.Sales.Single(s => s.ProductCount == 2).Units.Count);    // unidades separadas por medida
    }

    [Fact]
    public async Task SalesReport_GroupsByDayWeekAndMonth_WithEmptyPeriods()
    {
        var day = await SalesReport(SalesGrouping.Day);
        Assert.Equal(14, day.Summary.SalesByPeriod.Count);
        Assert.Equal(day.Summary.TotalSales, day.Summary.SalesByPeriod.Sum(p => p.SalesCount));
        Assert.Contains(day.Summary.SalesByPeriod, p => p.SalesCount == 0);

        var week = await SalesReport(SalesGrouping.Week);
        Assert.Equal(_start, week.Summary.SalesByPeriod[0].PeriodStart);         // recortado al período elegido
        Assert.Equal(_end, week.Summary.SalesByPeriod[^1].PeriodEnd);
        Assert.Equal(3, week.Summary.SalesByPeriod.Count);
        Assert.Equal(3, week.Summary.SalesByPeriod.Sum(p => p.SalesCount));

        var month = await SalesReport(SalesGrouping.Month);
        Assert.Single(month.Summary.SalesByPeriod);
        Assert.Equal(3, month.Summary.SalesByPeriod[0].SalesCount);
    }

    [Fact]
    public async Task SalesReport_MatchesDashboardIndicators()
    {
        var report = await SalesReport();
        var dashboard = await _ctx.Dashboard().GetSummaryAsync(new DashboardFilterDto { StartDate = _start, EndDate = _end });

        Assert.Equal(dashboard.SalesIndicators.TotalSales, report.Summary.TotalSales);
        Assert.Equal(dashboard.SalesIndicators.UnitsSold.Select(u => (u.UnitOfMeasure, u.Quantity)), report.Summary.UnitsSold.Select(u => (u.UnitOfMeasure, u.Quantity)));
    }

    [Fact]
    public async Task EmptyPeriod_AndInvalidFilters_AreHandled()
    {
        var empty = await SalesReport(start: _ctx.Today.AddDays(-200), end: _ctx.Today.AddDays(-150));
        Assert.True(empty.IsSuccessful);
        Assert.Equal(0, empty.Summary.TotalSales);
        Assert.Empty(empty.Sales);

        Assert.Contains("posterior a la final", (await SalesReport(start: _end, end: _start)).ErrorMessage);
        Assert.Contains("agrupación válida", (await SalesReport((SalesGrouping)9)).ErrorMessage);
        Assert.Contains("tipo de movimiento", (await _ctx.Reports().GetMovementReportAsync(new InventoryMovementReportFilterDto { MovementType = (MovementType)7 })).ErrorMessage);
        Assert.Contains("no existe", (await _ctx.Reports().GetMovementReportAsync(new InventoryMovementReportFilterDto { ProductId = 9999 })).ErrorMessage);
    }

    // Corrección 05B: filtro por producto combinado con fechas y agrupación.
    [Fact]
    public async Task SalesReport_FilteredByProduct_CountsSalesWithTheProduct_AndOnlyItsUnits()
    {
        var r = await _ctx.Reports().GetSalesReportAsync(new SalesReportFilterDto { StartDate = _start, EndDate = _end, GroupBy = SalesGrouping.Week, ProductId = _k.Id });

        Assert.True(r.IsSuccessful, r.ErrorMessage);
        Assert.Equal(1, r.Summary.TotalSales);                                          // solo la venta que incluye K
        Assert.Equal(2, Assert.Single(r.Sales).ProductCount);                          // la venta se muestra completa (2 productos)
        Assert.Equal(2, r.Sales[0].Items.Count);
        Assert.Equal(("KG", 1m), r.Sales[0].Units.Select(u => (u.UnitOfMeasure, u.Quantity)).Single()); // unidades solo de K
        Assert.Equal(("KG", 1m), r.Summary.UnitsSold.Select(u => (u.UnitOfMeasure, u.Quantity)).Single());
        Assert.Equal(_k.Id, r.Summary.TopSellingProducts.SelectMany(g => g.Products).Single().ProductId);
        Assert.Equal(1, r.Summary.SalesByPeriod.Sum(p => p.SalesCount));
        Assert.Equal(_k.Id, r.Filter.ProductId);

        var a = await _ctx.Reports().GetSalesReportAsync(new SalesReportFilterDto { StartDate = _start, EndDate = _end, ProductId = _a.Id });
        Assert.Equal(2, a.Summary.TotalSales);
        Assert.Equal(5, a.Summary.UnitsSold.Single().Quantity);                         // 2 + 3; las 50 fuera del período no cuentan

        var inactive = await _ctx.Reports().GetSalesReportAsync(new SalesReportFilterDto { StartDate = _start, EndDate = _end, ProductId = _inactive.Id });
        Assert.Equal(1, inactive.Summary.TotalSales);                                   // los inactivos conservan su historial

        var missing = await _ctx.Reports().GetSalesReportAsync(new SalesReportFilterDto { StartDate = _start, EndDate = _end, ProductId = 9999 });
        Assert.False(missing.IsSuccessful);
        Assert.Contains("no existe", missing.ErrorMessage);
    }

    [Fact]
    public async Task DefaultPeriod_IsLast30Days()
    {
        var r = await _ctx.Reports().GetSalesReportAsync(new SalesReportFilterDto());

        Assert.True(r.Period!.IsDefault);
        Assert.Equal(30, r.Period.DayCount);
        Assert.Equal(_ctx.Today, r.Period.EndDate);
    }

    [Fact]
    public async Task MovementReport_FiltersByTypeAndProduct_AndSeparatesCountsFromQuantities()
    {
        var all = await _ctx.Reports().GetMovementReportAsync(new InventoryMovementReportFilterDto { StartDate = _start, EndDate = _end });
        Assert.True(all.IsSuccessful, all.ErrorMessage);
        Assert.Equal(4, all.Summary.TotalMovements);
        Assert.Equal(2, all.Summary.TotalEntries);
        Assert.Equal(2, all.Summary.TotalExits);
        Assert.Equal(4, all.Movements.Count);
        var a = all.Summary.ByProduct.Single(p => p.ProductId == _a.Id);
        Assert.Equal((1, 10, 1, 2), (a.EntryCount, a.EntryQuantity, a.ExitCount, a.ExitQuantity));
        Assert.Equal("KG", all.Summary.ByProduct.Single(p => p.ProductId == _k.Id).UnitOfMeasure);

        var exits = await _ctx.Reports().GetMovementReportAsync(new InventoryMovementReportFilterDto { StartDate = _start, EndDate = _end, MovementType = MovementType.Exit });
        Assert.All(exits.Movements, m => Assert.Equal(MovementType.Exit, m.MovementType));
        Assert.Equal(0, exits.Summary.TotalEntries);
        Assert.Equal(2, exits.Summary.TotalMovements);

        var inactive = await _ctx.Reports().GetMovementReportAsync(new InventoryMovementReportFilterDto { StartDate = _start, EndDate = _end, ProductId = _inactive.Id });
        Assert.Equal(_inactive.Id, Assert.Single(inactive.Movements).ProductId);

        var dashboard = await _ctx.Dashboard().GetSummaryAsync(new DashboardFilterDto { StartDate = _start, EndDate = _end });
        Assert.Equal(dashboard.MovementIndicators.TotalEntries, all.Summary.TotalEntries);
        Assert.Equal(dashboard.MovementIndicators.TotalExits, all.Summary.TotalExits);
    }

    [Fact]
    public async Task Reports_DoNotModifyData()
    {
        var before = _ctx.Snapshot();

        await SalesReport(SalesGrouping.Week);
        await _ctx.Reports().GetMovementReportAsync(new InventoryMovementReportFilterDto { StartDate = _start, EndDate = _end });

        Assert.Equal(before, _ctx.Snapshot());
    }

    [Fact]
    public void Period_IncludesTheWholeLastDay()
    {
        var (period, _) = ReportPeriodRules.Resolve(_start, _end, _ctx.Today);

        Assert.Equal(_end.AddDays(1), ReportPeriodRules.EndExclusive(period!));
        Assert.Contains("3 años", ReportPeriodRules.Resolve(_ctx.Today.AddDays(-2000), _ctx.Today, _ctx.Today).Error);
    }
}

// HU-27 — TASK 27.13: visualizaciones con servicios simulados.
public class DashboardPredictiveTests
{
    private readonly Sprint5Context _ctx = new();
    private readonly StubForecastService _forecast = new();
    private readonly StubEvaluationService _evaluation = new();

    public DashboardPredictiveTests()
    {
        _forecast.Today = _ctx.Today;
        _ctx.ForecastService = _forecast;
        _ctx.EvaluationService = _evaluation;
    }

    private Task<DashboardPredictiveSummaryDto> Predictive(int? productId, int horizon = 14, SalesDataSource source = SalesDataSource.Real, TrainingPeriod period = TrainingPeriod.Last12Months)
        => _ctx.Dashboard().GetPredictiveSummaryAsync(new DashboardForecastFilterDto { ProductId = productId, ForecastHorizon = horizon, DataSource = source, HistoricalPeriod = period });

    [Fact]
    public async Task Chart_SeparatesHistoryAndForecast_InChronologicalOrder()
    {
        var p = _ctx.Product("A", stock: 50, minimum: 5);

        var r = await Predictive(p.Id);
        var chart = r.ForecastChart!;

        Assert.True(chart.ForecastAvailable);
        Assert.All(chart.HistoricalPoints, x => Assert.False(x.IsForecast));
        Assert.All(chart.ForecastPoints, x => Assert.True(x.IsForecast));
        Assert.True(chart.HistoricalPoints[^1].Period < chart.ForecastPoints[0].Period);
        Assert.Equal(chart.ForecastPoints.OrderBy(x => x.Period).Select(x => x.Period), chart.ForecastPoints.Select(x => x.Period));
        Assert.Equal(14, chart.ForecastPoints.Count);
        Assert.Equal(20, chart.TotalEstimatedDemand);
        Assert.Equal(1.25, chart.Metrics!.MAE);
        Assert.Equal(SalesDataSource.Real, chart.DataSource);
    }

    [Fact]
    public async Task WithoutForecast_NoFutureSeriesIsDrawn()
    {
        var p = _ctx.Product("A", stock: 50, minimum: 5);
        _forecast.Behavior = req =>
        {
            var f = StubForecastService.Failure(req, "Todavía no hay suficientes ventas registradas para calcular una predicción de este producto.");
            f.HistoricalPeriods = new() { new DailyDemandPointDto { Date = _ctx.Today.AddDays(-2), Quantity = 1 } };
            return f;
        };

        var chart = (await Predictive(p.Id)).ForecastChart!;

        Assert.False(chart.ForecastAvailable);
        Assert.Empty(chart.ForecastPoints);
        Assert.Single(chart.HistoricalPoints);
        Assert.Contains("suficientes ventas", chart.WarningMessage);
        Assert.Equal(0, _evaluation.Calls);
    }

    [Fact]
    public async Task ForecastWithoutEvaluation_ShowsTheLimitation()
    {
        var p = _ctx.Product("A", stock: 50, minimum: 5);
        _forecast.Behavior = req => _forecast.Success(req, 10, canEvaluate: false);

        var chart = (await Predictive(p.Id)).ForecastChart!;

        Assert.True(chart.ForecastAvailable);
        Assert.False(chart.EvaluationAvailable);
        Assert.Null(chart.Metrics);
        Assert.Contains("precisión", chart.WarningMessage);
    }

    [Fact]
    public async Task SyntheticSource_IsPassedAndIdentified()
    {
        var p = _ctx.Product("A", stock: 0, minimum: 5);

        var r = await Predictive(p.Id, source: SalesDataSource.Synthetic);

        Assert.Equal(SalesDataSource.Synthetic, r.ForecastChart!.DataSource);
        Assert.All(_forecast.Requests, x => Assert.Equal(SalesDataSource.Synthetic, x.DataSource));
        Assert.All(r.ReplenishmentRecommendations, x => Assert.Equal(SalesDataSource.Synthetic, x.DataSource));
    }

    [Fact]
    public async Task Alerts_AndRecommendations_ReuseHu23AndHu24_WithoutDuplicatePredictions()
    {
        var chartProduct = _ctx.Product("OUT", stock: 0, minimum: 5);
        _ctx.Product("LOW", stock: 2, minimum: 5);
        _ctx.Product("OK", stock: 90, minimum: 5);

        var r = await Predictive(chartProduct.Id);
        var alerts = await _ctx.AlertService.GetAlertsAsync(new InventoryAlertFilterDto());

        Assert.Equal(alerts.Summary.OutOfStockCount, r.OutOfStockCount);
        Assert.Equal(alerts.Summary.LowStockCount, r.LowStockCount);
        Assert.Equal(new[] { "OUT", "LOW" }, r.PriorityAlerts.Select(a => a.SKU));
        Assert.Equal(2, r.ReplenishmentRecommendations.Count);
        Assert.Equal(25, r.ReplenishmentRecommendations.Single(x => x.ProductId == chartProduct.Id).RecommendedQuantity);
        Assert.Equal(2, _forecast.Requests.Count);                                   // la predicción del gráfico no se repite
        Assert.Equal(1, _forecast.Requests.Count(x => x.ProductId == chartProduct.Id));
    }

    [Fact]
    public async Task ForecastErrors_DoNotHideAlertsOrRecommendations()
    {
        var p = _ctx.Product("A", stock: 0, minimum: 5);
        _forecast.Behavior = _ => throw new InvalidOperationException("SSA no disponible");

        var r = await Predictive(p.Id);

        Assert.True(r.ForecastChart!.IsTechnicalError);
        Assert.Equal(1, r.OutOfStockCount);
        Assert.Empty(r.ReplenishmentRecommendations);                        // un error no se muestra como recomendación
        Assert.Equal(1, r.ProductsNotEvaluated);                             // se informa aparte
        Assert.Null(r.RecommendationsErrorMessage);
    }

    [Fact]
    public async Task InvalidFilters_AreReported_AndNothingIsForecast()
    {
        var p = _ctx.Product("A", stock: 50, minimum: 5);

        Assert.Contains("entre 1 y 60", (await Predictive(p.Id, horizon: 0)).ForecastFilterError);
        Assert.Contains("historial válido", (await Predictive(p.Id, period: TrainingPeriod.Custom)).ForecastFilterError);
        Assert.Empty(_forecast.Requests);
    }

    [Fact]
    public async Task NoProductSelected_NoAlerts_AndNoChanges()
    {
        _ctx.Product("OK", stock: 90, minimum: 5);
        var before = _ctx.Snapshot();

        var r = await Predictive(null);

        Assert.Null(r.ForecastChart);
        Assert.Equal(0, r.TotalAlerts);
        Assert.Empty(r.ReplenishmentRecommendations);
        Assert.Empty(_forecast.Requests);
        Assert.Equal(before, _ctx.Snapshot());
    }
}
