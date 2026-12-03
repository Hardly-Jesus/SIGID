using SIGID.Application.Configuration;
using SIGID.Application.DTOs.Demand;
using SIGID.Application.Interfaces.Services;
using SIGID.Application.Services.Dashboard;
using SIGID.Application.Services.Demand;
using SIGID.Application.Services.Inventory;
using SIGID.Application.Services.Products;
using SIGID.Application.Services.Replenishment;
using SIGID.Application.Services.Reports;
using SIGID.Application.Services.Sales;
using SIGID.Domain.Entities;

namespace SIGID.Application.Tests.Fakes;

/// <summary>
/// Todos los servicios del Sprint 5 conectados a la base en memoria (con el motor SSA simulado).
/// </summary>
public class Sprint5Context
{
    public InMemoryDatabase Db { get; } = new();
    public DateTime Now { get; }
    public DateTime Today => Now.Date;
    public FixedTimeProvider Clock { get; }
    public DemandForecastOptions Options { get; } = new();
    public FakeForecastEngine Engine { get; } = new();
    public FakeProductRepository Products { get; }
    public FakeSaleRepository Sales { get; }
    public FakeInventoryMovementRepository Movements { get; }
    public ProductService ProductService { get; }
    public InventoryService InventoryService { get; }
    public SaleService SaleService { get; }
    public InventoryAlertService AlertService { get; }
    public IDemandForecastService ForecastService { get; set; }
    public IDemandForecastEvaluationService EvaluationService { get; set; }
    public Category Category { get; }
    public Supplier Supplier { get; }

    public Sprint5Context(DateTime? now = null)
    {
        Now = now ?? new DateTime(2026, 11, 19, 15, 0, 0);
        Clock = new FixedTimeProvider(Now);
        Products = new FakeProductRepository(Db);
        Sales = new FakeSaleRepository(Db);
        Movements = new FakeInventoryMovementRepository(Db);
        var categories = new FakeCategoryRepository(Db);
        var suppliers = new FakeSupplierRepository(Db);
        ProductService = new ProductService(Products, categories, suppliers);
        InventoryService = new InventoryService(Movements, Products);
        SaleService = new SaleService(Sales, Products, InventoryService, new FakeTransactionRunner(Db));
        AlertService = new InventoryAlertService(Products);
        var history = new DemandHistoryService(Sales, new FakeSyntheticSalesRepository(Db), Products, Clock);
        ForecastService = new DemandForecastService(history, Products, Engine, Options, Clock);
        EvaluationService = new DemandForecastEvaluationService(history, Products, Engine, Options, Clock);
        Category = Db.AddCategory("Alimentos");
        Supplier = Db.AddSupplier("Proveedor");
    }

    public Product Product(string sku, int stock, int minimum, bool active = true, bool? configured = null, string unit = "UND", int? maximum = null)
        => Db.AddProduct(sku, Category, Supplier, stock, minimum, active, configured, unit, maximum);

    public ReplenishmentRecommendationService Replenishment()
        => new(Products, AlertService, ForecastService, EvaluationService, Options, Clock);

    public DashboardService Dashboard()
        => new(Products, new FakeCategoryRepository(Db), new FakeSupplierRepository(Db), Movements, Sales,
            AlertService, ForecastService, EvaluationService, Replenishment(), Options, Clock);

    public ReportService Reports() => new(SaleService, InventoryService, Sales, Movements, Products, Clock);

    /// <summary>
    /// Ventas diarias hasta ayer (una venta por día).
    /// </summary>
    public void DailySales(Product product, int days, Func<int, int>? quantity = null)
    {
        for (var i = days; i >= 1; i--)
            Db.AddSale(Today.AddDays(-i).AddHours(10), product, quantity?.Invoke(i) ?? i % 4 + 1);
    }

    /// <summary>
    /// Instantánea de existencias, mínimos, movimientos y ventas para comprobar que una consulta no cambia nada.
    /// </summary>
    public string Snapshot()
        => string.Join("|", Db.Products.OrderBy(p => p.Id).Select(p => $"{p.Id}:{p.CurrentStock}:{p.MinimumStock}:{p.IsMinimumStockConfigured}:{p.IsActive}"))
           + $"#M{Db.Movements.Count}#S{Db.Sales.Count}#D{Db.Sales.Sum(s => s.Details.Count)}";
}

/// <summary>
/// Predicción controlada para probar la reposición y el dashboard sin entrenar el modelo.
/// </summary>
public class StubForecastService : IDemandForecastService
{
    public Func<DemandForecastRequestDto, DemandForecastResultDto>? Behavior { get; set; }

    public List<DemandForecastRequestDto> Requests { get; } = new();

    public DateTime Today { get; set; } = new(2026, 11, 19);

    public Task<DemandForecastResultDto> ForecastAsync(DemandForecastRequestDto request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        return Task.FromResult(Behavior?.Invoke(request) ?? Success(request, 20));
    }

    public Task<DemandDataAvailabilityDto> GetAvailabilityAsync(int productId, SalesDataSource dataSource, CancellationToken cancellationToken = default)
        => Task.FromResult(new DemandDataAvailabilityDto { ProductId = productId, CanForecast = true, CanEvaluate = true, Status = DemandDataStatus.Evaluable });

    /// <summary>
    /// Predicción válida cuya demanda total del horizonte es <paramref name="total"/>.
    /// </summary>
    public DemandForecastResultDto Success(DemandForecastRequestDto request, double total, bool canEvaluate = true)
    {
        var horizon = request.ForecastHorizon ?? 14;
        var perDay = total / horizon;
        var periods = Enumerable.Range(1, horizon)
            .Select(i => new DemandForecastPeriodDto { Date = Today.AddDays(i), PredictedQuantity = perDay, LowerBound = 0, UpperBound = perDay * 2 })
            .ToList();
        return new DemandForecastResultDto
        {
            ProductId = request.ProductId ?? 0,
            ProductName = "Producto",
            UnitOfMeasure = "UND",
            DataSource = request.DataSource,
            ReferenceDate = Today,
            TrainingPeriod = request.TrainingPeriod,
            ForecastHorizon = horizon,
            ForecastPeriods = periods,
            ForecastStartDate = periods[0].Date,
            ForecastEndDate = periods[^1].Date,
            TotalPredictedQuantity = total,
            AveragePredictedQuantity = perDay,
            HasPredictionBounds = true,
            HistoricalStartDate = Today.AddDays(-365),
            HistoricalEndDate = Today.AddDays(-1),
            HistoricalPeriods = Enumerable.Range(1, 30).Select(i => new DailyDemandPointDto { Date = Today.AddDays(-31 + i), Quantity = i % 3 }).ToList(),
            Availability = new DemandDataAvailabilityDto
            {
                CanForecast = true, CanEvaluate = canEvaluate,
                Status = canEvaluate ? DemandDataStatus.Evaluable : DemandDataStatus.ForecastOnly
            },
            IsSuccessful = true
        };
    }

    public static DemandForecastResultDto Failure(DemandForecastRequestDto request, string message, DemandDataStatus status = DemandDataStatus.InsufficientHistory) => new()
    {
        ProductId = request.ProductId ?? 0,
        DataSource = request.DataSource,
        ForecastHorizon = request.ForecastHorizon ?? 14,
        IsSuccessful = false,
        ErrorMessage = message,
        Availability = new DemandDataAvailabilityDto { Status = status, Message = message }
    };
}

/// <summary>
/// Evaluación controlada (HU-21).
/// </summary>
public class StubEvaluationService : IDemandForecastEvaluationService
{
    public int Calls { get; private set; }

    public bool Throw { get; set; }

    public Task<DemandForecastEvaluationResultDto> EvaluateAsync(DemandForecastEvaluationRequestDto request, CancellationToken cancellationToken = default)
    {
        Calls++;
        if (Throw)
            throw new InvalidOperationException("Error de evaluación");

        return Task.FromResult(new DemandForecastEvaluationResultDto
        {
            ProductId = request.ProductId ?? 0,
            DataSource = request.DataSource,
            IsSuccessful = true,
            MAE = 1.25, RMSE = 1.5, WAPE = 18.4,
            BaselineMAE = 1.4, BaselineRMSE = 1.7, BaselineWAPE = 20.1,
            EvaluationStartDate = new DateTime(2026, 11, 5),
            EvaluationEndDate = new DateTime(2026, 11, 18)
        });
    }
}
