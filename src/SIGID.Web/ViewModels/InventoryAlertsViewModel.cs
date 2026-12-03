using SIGID.Application.DTOs.Inventory;

namespace SIGID.Web.ViewModels;

/// <summary>
/// Pantalla de alertas de inventario (HU-23).
/// </summary>
public class InventoryAlertsViewModel
{
    public InventoryAlertResultDto Result { get; set; } = new();

    public string? SearchTerm { get; set; }

    public InventoryAlertType? Type { get; set; }

    public bool IncludeInactive { get; set; }

    public string? ErrorMessage { get; set; }

    public bool HasFilters => !string.IsNullOrWhiteSpace(SearchTerm) || Type.HasValue || IncludeInactive;
}
