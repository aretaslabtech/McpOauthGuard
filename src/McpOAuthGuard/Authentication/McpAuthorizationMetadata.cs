namespace McpOAuthGuard.Authentication;

/// <summary>
/// Runtime metadata used to publish well-known endpoints and validate access tokens.
/// </summary>
public class McpAuthorizationMetadata
{
    public string Realm { get; init; } = "McpOAuthGuard";

    public string TransportPath { get; init; } = "/mcp";

    public string ResourceMetadataPath { get; init; } = "/.well-known/oauth-protected-resource";

    public string ManifestPath { get; init; } = "/.well-known/mcp/manifest.json";

    public string ServerName { get; init; } = "McpOAuthGuard Server";

    public string Description { get; init; } = "Basic HTTP MCP server exposing McpOAuthGuard tools.";

    public string Version { get; init; } = "0.1.0";

    /// <summary>
    /// Canonical resource URI used to bind access tokens. If not provided the server host will be used at runtime.
    /// </summary>
    public string? CanonicalResource { get; init; }

    /// <summary>
    /// Authorization servers that issue tokens for this MCP server.
    /// </summary>
    public string[] AuthorizationServers { get; init; } = System.Array.Empty<string>();
}

