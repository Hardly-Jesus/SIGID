using SIGID.Application.DTOs.Demand;
using SIGID.Application.DTOs.Inventory;
using SIGID.Application.DTOs.Replenishment;
using SIGID.Application.Services.Replenishment;
using SIGID.Application.Tests.Fakes;

namespace SIGID.Application.Tests;

// HU-24 — TASK 24.12: fórmula con valores conocidos, sin entrenar el modelo.
public class ReplenishmentCalculatorTests
{
    [Fact]
    public void KnownExample_Stock8_Minimum5_Demand20_Recommends17()
    {
        var r = ReplenishmentCalculator.Calculate(currentStock: 8, minimumStock: 5, estimatedDemand: 20, wholeUnits: true);

        Assert.True(r.IsValid);
        Assert.Equal(25, r.TargetStock);
        Assert.Equal(17, r.RecommendedQuantity);
    }

    [Theory]
    [InlineData(0, 5, 20, 25)]        // agotado: demanda + mínimo
    [InlineData(3, 5, 20, 22)]        // existencias bajas: se descuentan las disponibles
    [InlineData(40, 5, 20, 0)]        // existencias suficientes
    [InlineData(10, 5, 0, 0)]         // demanda 0 y existencias sobre el mínimo
    [InlineData(2, 5, 0, 3)]          // demanda 0: solo recuperar el mínimo
    [InlineData(4, 0, 10, 6)]         // mínimo 0
    [InlineData(25, 5, 20, 0)]        // existencias = objetivo: nada que reponer
    public void Formula_CoversTheCasesOfTheStory(int stock, int minimum, double demand, int expected)
    {
        var r = ReplenishmentCalculator.Calculate(stock, minimum, demand, wholeUnits: true);

        Assert.Equal(expected, r.RecommendedQuantity);
        Assert.True(r.RecommendedQuantity >= 0);
    }

    [Fact]
    public void WholeUnits_RoundUp_AndFloatingNoiseDoesNotAddAUnit()
    {
        Assert.Equal(14, ReplenishmentCalculator.Calculate(8, 5, 16.37, wholeUnits: true).RecommendedQuantity);   // 13,37 → 14
        Assert.Equal(13.37m, ReplenishmentCalculator.Calculate(8, 5, 16.37, wholeUnits: true).UnroundedQuantity);
        Assert.Equal(17, ReplenishmentCalculator.Calculate(8, 5, 20.0000001, wholeUnits: true).RecommendedQuantity);
        Assert.Equal(1, ReplenishmentCalculator.Calculate(8, 5, 3.01, wholeUnits: true).RecommendedQuantity);      // 0,01 → 1
    }

    [Fact]
    public void FractionalUnits_KeepTwoDecimals_RoundingUp()
    {
        Assert.Equal(13.37m, ReplenishmentCalculator.Calculate(8, 5, 16.37, wholeUnits: false).RecommendedQuantity);
        Assert.Equal(0.01m, ReplenishmentCalculator.Calculate(8, 5, 3.01, wholeUnits: false).RecommendedQuantity);
        Assert.Equal(0m, ReplenishmentCalculator.Calculate(8, 5, 3.001, wholeUnits: false).RecommendedQuantity);   // la demanda se toma con 2 decimales
    }

    [Theory]
    [InlineData(-1, 5, 10)]
    [InlineData(5, -1, 10)]
    [InlineData(5, 5, -2)]
    [InlineData(5, 5, double.NaN)]
    [InlineData(5, 5, double.PositiveInfinity)]
    public void InvalidValues_AreRejected(int stock, int minimum, double demand)
    {
        var r = ReplenishmentCalculator.Calculate(stock, minimum, demand, wholeUnits: true);

        Assert.False(r.IsValid);
        Assert.NotNull(r.ErrorMessage);
    }

    [Fact]
    public void MinimumOnly_RecoversTheMinimum()
    {
        Assert.Equal(7, ReplenishmentCalculator.CalculateMinimumOnly(3, 10, true).RecommendedQuantity);
        Assert.Equal(0, ReplenishmentCalculator.CalculateMinimumOnly(12, 10, true).RecommendedQuantity);
    }
}

// HU-24 — TASK 24.5 a 24.8 y 24.12: servicio con una predicción controlada.
public class ReplenishmentServiceTests
{
    private readonly Sprint5Context _ctx = new();
    private readonly StubForecastService _forecast = new();
    private readonly StubEvaluationService _evaluation = new();

    public ReplenishmentServiceTests()
    {
        _forecast.Today = _ctx.Today;
        _ctx.ForecastService = _forecast;
        _ctx.EvaluationService = _evaluation;
    }

    private Task<ReplenishmentRecommendationResultDto> One(int productId, int? horizon = 14, SalesDataSource source = SalesDataSource.Real, bool evaluation = false)
        => _ctx.Replenishment().GetRecommendationAsync(new ReplenishmentRecommendationRequestDto { ProductId = productId, ForecastHorizon = horizon, DataSource = source, IncludeEvaluation = evaluation });

    [Fact]
    public async Task Predictive_UsesStockMinimumAndForecastOfTheSameHorizon()
    {
        var p = _ctx.Product("A", stock: 8, minimum: 5);
        var before = _ctx.Snapshot();

        var result = await One(p.Id, horizon: 10);
        var r = Assert.Single(result.Recommendations);

        Assert.True(result.IsSuccessful);
        Assert.Equal(RecommendationType.Predictive, r.RecommendationType);
        Assert.Equal(20, r.EstimatedDemand);
        Assert.Equal(25, r.TargetStock);
        Assert.Equal(17, r.RecommendedQuantity);
        Assert.Equal(InventoryAlertType.NearMinimum, r.AlertType);   // 8 ≤ 5 + 3: próximo al mínimo
        Assert.Equal(10, r.ForecastHorizon);
        var request = Assert.Single(_forecast.Requests);
        Assert.Equal(p.Id, request.ProductId);
        Assert.Equal(10, request.ForecastHorizon);
        Assert.Equal(SalesDataSource.Real, request.DataSource);
        Assert.Equal(before, _ctx.Snapshot());                 // no cambia existencias, mínimos, movimientos ni ventas
    }

    [Fact]
    public async Task SyntheticSource_IsForwarded_AndIdentified()
    {
        var p = _ctx.Product("A", stock: 0, minimum: 5);

        var r = Assert.Single((await One(p.Id, source: SalesDataSource.Synthetic)).Recommendations);

        Assert.Equal(SalesDataSource.Synthetic, r.DataSource);
        Assert.Equal(SalesDataSource.Synthetic, _forecast.Requests.Single().DataSource);
        Assert.Equal(InventoryAlertType.OutOfStock, r.AlertType);
        Assert.Equal(25, r.RecommendedQuantity);
    }

    [Fact]
    public async Task WithoutForecast_DoesNotInventDemand_AndUsesMinimumOnly()
    {
        var p = _ctx.Product("A", stock: 3, minimum: 10);
        _forecast.Behavior = req => StubForecastService.Failure(req, "Todavía no hay suficientes ventas registradas para calcular una predicción de este producto.");

        var r = Assert.Single((await One(p.Id)).Recommendations);

        Assert.Equal(RecommendationType.MinimumOnly, r.RecommendationType);
        Assert.False(r.ForecastAvailable);
        Assert.Null(r.EstimatedDemand);
        Assert.Equal(7, r.RecommendedQuantity);
        Assert.Contains("no predictivo", r.Message);
        Assert.Contains("suficientes ventas", r.ForecastMessage);
        Assert.Equal(DemandDataStatus.InsufficientHistory, r.AvailabilityStatus);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(-3)]
    public async Task InvalidForecastValues_AreNotUsed(double value)
    {
        var p = _ctx.Product("A", stock: 3, minimum: 10);
        _forecast.Behavior = req =>
        {
            var f = _forecast.Success(req, 20);
            f.ForecastPeriods[0].PredictedQuantity = value;
            return f;
        };

        var r = Assert.Single((await One(p.Id)).Recommendations);

        Assert.Equal(RecommendationType.MinimumOnly, r.RecommendationType);
        Assert.False(r.ForecastAvailable);
    }

    [Fact]
    public async Task ForecastForAnotherProductOrHorizon_IsRejected()
    {
        var p = _ctx.Product("A", stock: 3, minimum: 10);
        _forecast.Behavior = req => _forecast.Success(new DemandForecastRequestDto { ProductId = req.ProductId + 1, ForecastHorizon = req.ForecastHorizon }, 20);
        Assert.False(Assert.Single((await One(p.Id)).Recommendations).ForecastAvailable);

        _forecast.Behavior = req => _forecast.Success(new DemandForecastRequestDto { ProductId = req.ProductId, ForecastHorizon = 7 }, 20);
        Assert.False(Assert.Single((await One(p.Id, horizon: 14)).Recommendations).ForecastAvailable);
    }

    [Fact]
    public async Task PendingMinimum_AndInactiveProducts_AreNotCalculated()
    {
        var pending = _ctx.Product("P", stock: 3, minimum: 0, configured: false);
        var inactive = _ctx.Product("I", stock: 0, minimum: 5, active: false);

        var rp = Assert.Single((await One(pending.Id)).Recommendations);
        Assert.Equal(RecommendationType.NotAvailable, rp.RecommendationType);
        Assert.Null(rp.RecommendedQuantity);
        Assert.Contains("Configura el nivel mínimo", rp.Message);
        Assert.True(rp.ForecastAvailable);                       // la demanda se informa, pero no se calcula la cantidad

        var ri = Assert.Single((await One(inactive.Id)).Recommendations);
        Assert.Equal(RecommendationType.NotAvailable, ri.RecommendationType);
        Assert.Contains("inactivo", ri.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(61)]
    public async Task InvalidHorizon_IsRejected(int horizon)
    {
        var p = _ctx.Product("A", stock: 3, minimum: 10);

        var result = await One(p.Id, horizon: horizon);

        Assert.False(result.IsSuccessful);
        Assert.Contains("entre 1 y 60", result.ErrorMessage);
        Assert.Empty(_forecast.Requests);
    }

    [Fact]
    public async Task MissingProduct_AndInvalidSource_AreRejected()
    {
        var missing = await One(9999);
        Assert.False(missing.IsSuccessful);
        Assert.Contains("no existe", missing.ErrorMessage);

        var p = _ctx.Product("A", stock: 3, minimum: 10);
        var invalid = await One(p.Id, source: (SalesDataSource)9);
        Assert.False(invalid.IsSuccessful);
        Assert.Contains("origen de datos", invalid.ErrorMessage);

        var noId = await _ctx.Replenishment().GetRecommendationAsync(new ReplenishmentRecommendationRequestDto { ForecastHorizon = 14 });
        Assert.Contains("Selecciona un producto", noId.ErrorMessage);
    }

    [Fact]
    public async Task Evaluation_IsIncludedOnlyWhenRequestedAndAvailable()
    {
        var p = _ctx.Product("A", stock: 3, minimum: 10);

        var withMetrics = Assert.Single((await One(p.Id, evaluation: true)).Recommendations);
        Assert.True(withMetrics.EvaluationAvailable);
        Assert.Equal(1.25, withMetrics.Metrics!.MAE);

        _forecast.Behavior = req => _forecast.Success(req, 20, canEvaluate: false);
        var withoutEvaluation = Assert.Single((await One(p.Id, evaluation: true)).Recommendations);
        Assert.False(withoutEvaluation.EvaluationAvailable);
        Assert.Null(withoutEvaluation.Metrics);
        Assert.Equal(1, _evaluation.Calls);
    }

    [Fact]
    public async Task SeveralProducts_AreOrderedCountedAndIsolatedFromErrors()
    {
        var outOfStock = _ctx.Product("OUT", stock: 0, minimum: 5);
        var low = _ctx.Product("LOW", stock: 3, minimum: 5);
        var futureDemand = _ctx.Product("FUT", stock: 10, minimum: 5);       // sin alerta, pero la demanda supera el stock
        var enough = _ctx.Product("OK", stock: 500, minimum: 5);
        var noForecast = _ctx.Product("NOF", stock: 50, minimum: 5);
        var broken = _ctx.Product("ERR", stock: 50, minimum: 5);
        _ctx.Product("INA", stock: 0, minimum: 5, active: false);
        _forecast.Behavior = req =>
        {
            if (req.ProductId == broken.Id) throw new InvalidOperationException("fallo");
            if (req.ProductId == noForecast.Id) return StubForecastService.Failure(req, "Sin historial");
            return _forecast.Success(req, 20);
        };

        var result = await _ctx.Replenishment().GetRecommendationsAsync(new ReplenishmentListRequestDto { ForecastHorizon = 14 });

        Assert.True(result.IsSuccessful);
        Assert.Equal(6, result.TotalProducts);                               // el inactivo no se incluye
        // Corrección 04B: solo cantidades positivas, rojo, naranja y luego sin alerta.
        Assert.Equal(new[] { "OUT", "LOW", "FUT" }, result.Recommendations.Select(r => r.SKU));
        Assert.All(result.Recommendations, r => Assert.True(r.RecommendedQuantity > 0));
        Assert.Equal(3, result.ProductsRequiringReplenishment);
        Assert.Equal(3, result.PredictiveRecommendations);
        Assert.Equal(0, result.NonPredictiveRecommendations);
        Assert.Equal(2, result.ProductsWithoutForecast);
        Assert.Equal(2, result.ProductsWithZeroRecommendation);              // NOF (no predictivo, 0) y OK: no se listan
        var fut = result.Recommendations.Single(r => r.SKU == "FUT");
        Assert.Null(fut.AlertType);                                          // positiva aunque no tenga alerta
        Assert.Equal(15, fut.RecommendedQuantity);
        Assert.Equal(1, result.ProductsNotEvaluated);                        // el error se informa aparte, no como cero
        Assert.Equal("ERR", Assert.Single(result.NotEvaluated).SKU);
        Assert.Equal(result.TotalProducts, result.ProductsRequiringReplenishment + result.ProductsWithZeroRecommendation + result.ProductsNotEvaluated);
    }

    // Corrección 04B: la consulta individual conserva el resultado cero con un mensaje claro.
    [Fact]
    public async Task SingleQuery_WithZero_IsShown_WithNoReplenishmentMessage()
    {
        var p = _ctx.Product("OK", stock: 500, minimum: 5);

        var result = await One(p.Id);
        var r = Assert.Single(result.Recommendations);

        Assert.Equal(0, r.RecommendedQuantity);
        Assert.False(r.RequiresReplenishment);
        Assert.Contains("no necesita reposición", r.Message);
    }

    [Fact]
    public async Task GeneralList_WithoutPositiveQuantities_IsEmpty_ButKeepsTheCounts()
    {
        _ctx.Product("A", stock: 500, minimum: 5);
        _ctx.Product("B", stock: 400, minimum: 5);
        _forecast.Behavior = req => _forecast.Success(req, 1);

        var result = await _ctx.Replenishment().GetRecommendationsAsync(new ReplenishmentListRequestDto { ForecastHorizon = 14 });

        Assert.True(result.IsSuccessful);
        Assert.Empty(result.Recommendations);
        Assert.Equal(2, result.TotalProducts);
        Assert.Equal(2, result.ProductsWithZeroRecommendation);
        Assert.Equal(0, result.ProductsNotEvaluated);
    }

    [Fact]
    public async Task KnownForecasts_AreReused_InsteadOfTrainingAgain()
    {
        var a = _ctx.Product("A", stock: 0, minimum: 5);
        var b = _ctx.Product("B", stock: 0, minimum: 5);
        var known = _forecast.Success(new DemandForecastRequestDto { ProductId = a.Id, ForecastHorizon = 14 }, 30);

        var result = await _ctx.Replenishment().GetRecommendationsAsync(new ReplenishmentListRequestDto
        {
            ForecastHorizon = 14,
            ProductIds = new[] { a.Id, b.Id },
            KnownForecasts = new Dictionary<int, DemandForecastResultDto> { [a.Id] = known }
        });

        Assert.Equal(b.Id, Assert.Single(_forecast.Requests).ProductId);
        Assert.Equal(35, result.Recommendations.Single(r => r.ProductId == a.Id).RecommendedQuantity);
    }

    [Fact]
    public async Task Recalculates_WhenStockMinimumOrHorizonChange()
    {
        var p = _ctx.Product("A", stock: 8, minimum: 5);
        _forecast.Behavior = req => _forecast.Success(req, (req.ForecastHorizon ?? 14) * 2.0);   // 2 por día

        Assert.Equal(25, (await One(p.Id, horizon: 14)).Recommendations[0].RecommendedQuantity); // 28 + 5 − 8
        p.CurrentStock = 20;
        Assert.Equal(13, (await One(p.Id, horizon: 14)).Recommendations[0].RecommendedQuantity);
        await _ctx.ProductService.UpdateMinimumStockAsync(p.Id, 10);
        Assert.Equal(18, (await One(p.Id, horizon: 14)).Recommendations[0].RecommendedQuantity);
        Assert.Equal(4, (await One(p.Id, horizon: 7)).Recommendations[0].RecommendedQuantity);
    }
}

// Integración con el servicio predictivo real (motor SSA simulado): historial insuficiente.
public class ReplenishmentWithForecastServiceTests
{
    [Fact]
    public async Task InsufficientHistory_GivesNonPredictiveResult()
    {
        var ctx = new Sprint5Context();
        var p = ctx.Product("A", stock: 2, minimum: 6);
        ctx.DailySales(p, 20);   // menos de 56 días

        var r = Assert.Single((await ctx.Replenishment().GetRecommendationAsync(new ReplenishmentRecommendationRequestDto { ProductId = p.Id, ForecastHorizon = 14 })).Recommendations);

        Assert.Equal(RecommendationType.MinimumOnly, r.RecommendationType);
        Assert.Equal(4, r.RecommendedQuantity);
        Assert.NotNull(r.ForecastMessage);
    }

    [Fact]
    public async Task EnoughHistory_UsesTheSsaForecastTotal()
    {
        var ctx = new Sprint5Context();
        var p = ctx.Product("A", stock: 2, minimum: 6);
        ctx.DailySales(p, 120, _ => 3);          // el motor simulado repite el promedio: 3 por día
        ctx.Engine.Behavior = (series, horizon) => new() { Forecast = Enumerable.Repeat(3f, horizon).ToArray(), LowerBound = new float[horizon], UpperBound = Enumerable.Repeat(6f, horizon).ToArray() };

        var r = Assert.Single((await ctx.Replenishment().GetRecommendationAsync(new ReplenishmentRecommendationRequestDto { ProductId = p.Id, ForecastHorizon = 10 })).Recommendations);

        Assert.Equal(RecommendationType.Predictive, r.RecommendationType);
        Assert.Equal(30, r.EstimatedDemand);
        Assert.Equal(34, r.RecommendedQuantity);   // 30 + 6 − 2
        Assert.Equal(ctx.Today.AddDays(1), r.ForecastStartDate);
    }
}
