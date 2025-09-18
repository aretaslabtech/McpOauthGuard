namespace McpOAuthGuard;

public static class GuardUtilities
{
    /// <summary>
    /// Limpia el texto de entrada y lo normaliza. Útil para preparar secretos antes de comparar.
    /// </summary>
    /// <param name="input">Cadena de entrada.</param>
    /// <returns>Cadena normalizada en mayúsculas sin espacios al inicio ni final.</returns>
    public static string Normalize(string? input) => (input ?? string.Empty).Trim().ToUpperInvariant();
}

