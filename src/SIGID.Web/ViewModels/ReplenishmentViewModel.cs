using SIGID.Application.DTOs;
using SIGID.Application.DTOs.Demand;
using SIGID.Application.DTOs.Replenishment;

namespace SIGID.Web.ViewModels;

/// <summary>
/// Filtros de las recomendaciones de reposición (se leen de la URL para poder compartirlas y volver).
/// </summary>
public class ReplenishmentFilterViewModel
{
    /// <summary>
    /// null = todos los productos activos.
    /// </summary>
    public int? ProductId { get; set; }

    public SalesDataSource DataSource { get; set; } = SalesDataSource.Real;

    public int? ForecastHorizon { get; set; }
}

/// <summary>
/// Pantalla de recomendaciones de reposición (HU-24).
/// </summary>
public class ReplenishmentViewModel
{
    public ReplenishmentFilterViewModel Filter { get; set; } = new();

    public IReadOnlyList<ProductDto> Products { get; set; } = Array.Empty<ProductDto>();

    public int MinHorizon { get; set; }

    public int MaxHorizon { get; set; }

    public bool HasQuery { get; set; }

    public bool IsSingleProduct => Filter.ProductId.HasValue;

    public ReplenishmentRecommendationResultDto? Result { get; set; }

    /// <summary>
    /// Recomendaciones a mostrar (en la consulta general, solo las de cantidad positiva).
    /// </summary>
    public IReadOnlyList<ReplenishmentRecommendationDto> Items { get; set; } = Array.Empty<ReplenishmentRecommendationDto>();

    public string? ErrorMessage { get; set; }
}
