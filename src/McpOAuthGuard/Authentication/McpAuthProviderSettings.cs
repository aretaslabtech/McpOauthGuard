namespace McpOAuthGuard.Authentication;

/// <summary>
/// Strongly typed subset of OAuth provider settings expected in configuration.
/// </summary>
public class McpAuthProviderSettings
{
    public string? Domain { get; set; }

    public string? Audience { get; set; }

    public string? AuthorizationServerUrl { get; set; }

    public string? Resource { get; set; }

    public bool? RequireHttpsMetadata { get; set; }

    /// <summary>
    /// Allows disabling JWT validation for local development. Never use in production.
    /// </summary>
    public bool? DisableJwtValidation { get; set; }
}
