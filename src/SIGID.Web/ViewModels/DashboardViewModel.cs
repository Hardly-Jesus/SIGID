using SIGID.Application.DTOs;
using SIGID.Application.DTOs.Dashboard;
using SIGID.Application.DTOs.Demand;

namespace SIGID.Web.ViewModels;

/// <summary>
/// Filtros del dashboard: período de los indicadores (HU-25) y gráfico de demanda (HU-27).
/// </summary>
public class DashboardFilterViewModel
{
    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public int? ProductId { get; set; }

    public SalesDataSource DataSource { get; set; } = SalesDataSource.Real;

    public int? ForecastHorizon { get; set; }

    public TrainingPeriod HistoricalPeriod { get; set; } = TrainingPeriod.Last12Months;
}

/// <summary>
/// Datos del dashboard. Solo presenta lo que calculan los servicios de Application.
/// </summary>
public class DashboardViewModel
{
    public DashboardSummaryDto Summary { get; set; } = new();

    public DashboardPredictiveSummaryDto Predictive { get; set; } = new();

    public DashboardFilterViewModel Filter { get; set; } = new();

    public IReadOnlyList<ProductDto> Products { get; set; } = Array.Empty<ProductDto>();

    public int MinHorizon { get; set; }

    public int MaxHorizon { get; set; }

    /// <summary>
    /// Gráfico de demanda del producto elegido (null si no hay datos que dibujar).
    /// </summary>
    public DemandChartViewModel? Chart { get; set; }

    /// <summary>
    /// Opciones del historial del gráfico (las de la predicción, sin el personalizado).
    /// </summary>
    public static IReadOnlyList<TrainingPeriod> HistoricalPeriods { get; } = Enum.GetValues<TrainingPeriod>().Where(p => p != TrainingPeriod.Custom).ToList();
}
