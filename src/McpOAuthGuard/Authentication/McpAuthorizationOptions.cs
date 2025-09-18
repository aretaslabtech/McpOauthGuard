namespace McpOAuthGuard.Authentication;

/// <summary>
/// Metadata options for publishing MCP well-known endpoints and configuring authorization.
/// </summary>
public class McpAuthorizationOptions
{
    /// <summary>
    /// Configuration section name that contains Auth0 (or OAuth provider) settings.
    /// </summary>
    public string AuthSectionName { get; set; } = "Auth0";

    /// <summary>
    /// Friendly name used in the MCP manifest.
    /// </summary>
    public string ServerName { get; set; } = "McpOAuthGuard Server";

    /// <summary>
    /// Human readable description for the manifest.
    /// </summary>
    public string Description { get; set; } = "Basic HTTP MCP server exposing McpOAuthGuard tools.";

    /// <summary>
    /// Version exposed in the manifest.
    /// </summary>
    public string Version { get; set; } = "0.1.0";

    /// <summary>
    /// Realm returned in WWW-Authenticate headers.
    /// </summary>
    public string Realm { get; set; } = "McpOAuthGuard";

    /// <summary>
    /// Base path for the MCP transport.
    /// </summary>
    public string TransportPath { get; set; } = "/mcp";

    /// <summary>
    /// Path that publishes OAuth protected resource metadata.
    /// </summary>
    public string ResourceMetadataPath { get; set; } = "/.well-known/oauth-protected-resource";

    /// <summary>
    /// Path that publishes the MCP manifest.
    /// </summary>
    public string ManifestPath { get; set; } = "/.well-known/mcp/manifest.json";
}

