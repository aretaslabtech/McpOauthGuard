using System.ComponentModel;
using ModelContextProtocol.Server;
using McpOAuthGuard;

namespace McpOAuthGuard.Server.Tools;

[McpServerToolType]
public static class NormalizationTool
{
    [McpServerTool(Name = "normalize_text"), Description("Normaliza cadenas eliminando espacios extremos y convirtiéndolas a mayúsculas invariantes.")]
    public static string NormalizeText(string? input) => GuardUtilities.Normalize(input);
}
