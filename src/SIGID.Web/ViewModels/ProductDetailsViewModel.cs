using SIGID.Domain.Enums;
using SIGID.Application.DTOs.Inventory;

namespace SIGID.Web.ViewModels;

/// <summary>
/// Detalle de un producto con su nivel mínimo (HU-22).
/// </summary>
public class ProductDetailsViewModel
{
    public ProductViewModel Product { get; set; } = new();

    public StockStatus StockStatus { get; set; }

    /// <summary>
    /// Valor escrito en el formulario del nivel mínimo (se conserva si hay un error).
    /// </summary>
    public string? MinimumStockInput { get; set; }

    public string? MinimumStockError { get; set; }
}
