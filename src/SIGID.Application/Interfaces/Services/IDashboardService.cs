using SIGID.Application.DTOs;
using SIGID.Application.DTOs.Dashboard;

namespace SIGID.Application.Interfaces.Services;

public interface IDashboardService
{
    /// <summary>
    /// Indicadores generales (HU-25). Sin filtro se usan los últimos 30 días para ventas y movimientos.
    /// </summary>
    Task<DashboardSummaryDto> GetSummaryAsync(DashboardFilterDto? filter = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gráfico de demanda, alertas y recomendaciones del dashboard (HU-27).
    /// </summary>
    Task<DashboardPredictiveSummaryDto> GetPredictiveSummaryAsync(DashboardForecastFilterDto filter, CancellationToken cancellationToken = default);
}
