using SIGID.Application.DTOs.Replenishment;

namespace SIGID.Application.Interfaces.Services;

/// <summary>
/// Recomendaciones de reposición (HU-24): existencias actuales + nivel mínimo + demanda estimada por SSA (EP-05).
/// Solo calcula sugerencias: no registra compras, órdenes ni movimientos.
/// </summary>
public interface IReplenishmentRecommendationService
{
    Task<ReplenishmentRecommendationResultDto> GetRecommendationAsync(ReplenishmentRecommendationRequestDto request, CancellationToken cancellationToken = default);

    Task<ReplenishmentRecommendationResultDto> GetRecommendationsAsync(ReplenishmentListRequestDto request, CancellationToken cancellationToken = default);
}
