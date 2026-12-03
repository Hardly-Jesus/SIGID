using SIGID.Application.DTOs.Dashboard;
using SIGID.Application.DTOs.Demand;
using SIGID.Web.ViewModels;

namespace SIGID.Web.Extensions;

/// <summary>
/// Prepara los datos de los gráficos a partir de los resultados de los servicios.
/// Solo reordena valores para dibujarlos; no los modifica.
/// </summary>
public static class DemandCharts
{
    /// <summary>
    /// Gráfico del análisis histórico (HU-18): una línea con las cantidades de cada período.
    /// </summary>
    public static DemandChartViewModel ForAnalysis(SalesAnalysisResultDto result)
    {
        return new DemandChartViewModel
        {
            Description = $"Evolución de las ventas de {result.ProductName} {DemandFormat.GroupingUnit(result.GroupBy)}.",
            Labels = result.Periods.Select(p => DemandFormat.ChartLabel(p.Period, result.GroupBy)).ToList(),
            Series =
            {
                new DemandChartSeries
                {
                    Name = "Cantidad vendida",
                    Kind = DemandChartSeriesKind.History,
                    Values = result.Periods.Select(p => (double?)p.TotalQuantity).ToArray()
                }
            }
        };
    }

    /// <summary>
    /// Gráfico de la predicción (HU-20): historial reciente y, a continuación, el pronóstico.
    /// </summary>
    public static DemandChartViewModel ForForecast(DemandForecastViewModel model)
    {
        var history = model.HistoricalPeriods;
        var forecast = model.ForecastPeriods;

        // Eje de fechas continuo: si entre el historial y el pronóstico queda un día (hoy,
        // que todavía no termina), ese día aparece en el eje sin valor.
        var firstDate = history.Count > 0 ? history[0].Date : forecast[0].Date;
        var lastDate = forecast[^1].Date;
        var total = (lastDate - firstDate).Days + 1;

        var labels = new List<string>();
        var historyValues = new double?[total];
        var forecastValues = new double?[total];
        var lower = new double?[total];
        var upper = new double?[total];

        for (var i = 0; i < total; i++)
            labels.Add(DemandFormat.ShortDate(firstDate.AddDays(i)));

        foreach (var point in history)
            historyValues[(point.Date - firstDate).Days] = point.Quantity;

        foreach (var period in forecast)
        {
            var index = (period.Date - firstDate).Days;
            forecastValues[index] = period.PredictedQuantity;
            if (model.HasPredictionBounds)
            {
                lower[index] = period.LowerBound;
                upper[index] = period.UpperBound;
            }
        }

        return new DemandChartViewModel
        {
            Description = $"Ventas recientes y demanda estimada de {model.ProductName} del {DemandFormat.Date(model.ForecastStartDate)} al {DemandFormat.Date(model.ForecastEndDate)}.",
            Labels = labels,
            Series =
            {
                new DemandChartSeries { Name = "Ventas históricas", Kind = DemandChartSeriesKind.History, Values = historyValues },
                new DemandChartSeries { Name = "Demanda estimada", Kind = DemandChartSeriesKind.Forecast, Values = forecastValues }
            },
            LowerBound = model.HasPredictionBounds ? lower : null,
            UpperBound = model.HasPredictionBounds ? upper : null,
            BandName = "Rango estimado (no garantizado)",
            DividerIndex = history.Count > 0 ? (forecast[0].Date - firstDate).Days : null,
            DividerLabel = "Inicio del pronóstico"
        };
    }

    /// <summary>
    /// Gráfico de la evaluación (HU-21): cantidades reales frente a las estimadas.
    /// </summary>
    public static DemandChartViewModel ForEvaluation(DemandForecastEvaluationResultDto result)
    {
        var periods = result.EvaluationPeriods;
        return new DemandChartViewModel
        {
            Description = $"Comparación entre las ventas reales y las estimadas de {result.ProductName} del {DemandFormat.Date(result.EvaluationStartDate)} al {DemandFormat.Date(result.EvaluationEndDate)}.",
            Labels = periods.Select(p => DemandFormat.ShortDate(p.Date)).ToList(),
            Series =
            {
                new DemandChartSeries { Name = "Cantidad real", Kind = DemandChartSeriesKind.Actual, Values = periods.Select(p => (double?)p.ActualQuantity).ToArray() },
                new DemandChartSeries { Name = "Estimación SSA", Kind = DemandChartSeriesKind.Forecast, Values = periods.Select(p => (double?)p.PredictedQuantity).ToArray() },
                new DemandChartSeries { Name = "Referencia (último valor)", Kind = DemandChartSeriesKind.Reference, Values = periods.Select(p => (double?)p.BaselineQuantity).ToArray() }
            }
        };
    }

    /// <summary>
    /// Gráfico del dashboard (HU-27): ventas diarias registradas y, si hay predicción válida, la demanda estimada.
    /// Los días se ubican en un eje continuo; los que no tienen dato quedan vacíos (no se inventan valores).
    /// </summary>
    public static DemandChartViewModel? ForDashboard(DashboardForecastChartDto chart)
    {
        var history = chart.HistoricalPoints;
        var forecast = chart.ForecastPoints;
        if (history.Count == 0 && forecast.Count == 0)
            return null;

        var firstDate = history.Count > 0 ? history[0].Period : forecast[0].Period;
        var lastDate = forecast.Count > 0 ? forecast[^1].Period : history[^1].Period;
        var total = (lastDate - firstDate).Days + 1;

        var labels = new List<string>();
        var historyValues = new double?[total];
        var forecastValues = new double?[total];
        var lower = new double?[total];
        var upper = new double?[total];
        var hasBand = forecast.Count > 0 && forecast.All(p => p.LowerBound.HasValue && p.UpperBound.HasValue);

        for (var i = 0; i < total; i++)
            labels.Add(DemandFormat.ShortDate(firstDate.AddDays(i)));

        foreach (var point in history)
            historyValues[(point.Period - firstDate).Days] = point.Quantity;

        foreach (var point in forecast)
        {
            var index = (point.Period - firstDate).Days;
            forecastValues[index] = point.Quantity;
            if (hasBand)
            {
                lower[index] = point.LowerBound;
                upper[index] = point.UpperBound;
            }
        }

        var unit = chart.UnitOfMeasure;
        var model = new DemandChartViewModel
        {
            Description = forecast.Count > 0
                ? $"Ventas registradas y demanda estimada de {chart.ProductName} en {unit}, del {DemandFormat.Date(firstDate)} al {DemandFormat.Date(lastDate)}."
                : $"Ventas registradas de {chart.ProductName} en {unit}, del {DemandFormat.Date(firstDate)} al {DemandFormat.Date(lastDate)}. No hay predicción disponible.",
            Labels = labels,
            Series = { new DemandChartSeries { Name = $"Ventas registradas ({unit})", Kind = DemandChartSeriesKind.History, Values = historyValues } },
            FormatValue = (kind, value) => kind == DemandChartSeriesKind.Forecast
                ? QuantityFormat.EstimateNumber(value, unit) + " (estimado)"
                : DemandFormat.Quantity(value)
        };

        if (forecast.Count > 0)
        {
            model.Series.Add(new DemandChartSeries { Name = $"Demanda estimada ({unit})", Kind = DemandChartSeriesKind.Forecast, Values = forecastValues });
            model.LowerBound = hasBand ? lower : null;
            model.UpperBound = hasBand ? upper : null;
            model.BandName = "Rango estimado (no garantizado)";
            model.DividerIndex = history.Count > 0 ? (forecast[0].Period - firstDate).Days : null;
            model.DividerLabel = "Inicio del pronóstico";
        }

        return model;
    }
}
