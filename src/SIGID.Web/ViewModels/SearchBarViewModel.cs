namespace SIGID.Web.ViewModels;

/// <summary>
/// Barra de búsqueda de los listados de Productos, Categorías y Proveedores (mismo diseño en los tres).
/// </summary>
public class SearchBarViewModel
{
    public string? Term { get; set; }

    public string Label { get; set; } = "Buscar";

    public string Placeholder { get; set; } = "Buscar…";

    /// <summary>
    /// Ayuda breve sobre los campos en los que se busca.
    /// </summary>
    public string? Hint { get; set; }

    public bool HasTerm => !string.IsNullOrWhiteSpace(Term);
}
