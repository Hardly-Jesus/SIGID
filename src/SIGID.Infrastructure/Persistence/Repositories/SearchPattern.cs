namespace SIGID.Infrastructure.Persistence.Repositories;

/// <summary>
/// Patrón LIKE para buscar texto que "contiene" el término. Escapa los caracteres especiales
/// para que el término se busque tal cual (sin SQL armado a mano).
/// </summary>
internal static class SearchPattern
{
    public const string Escape = "\\";

    public static string Contains(string term)
    {
        var escaped = term.Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_")
            .Replace("[", "\\[");
        return $"%{escaped}%";
    }
}
