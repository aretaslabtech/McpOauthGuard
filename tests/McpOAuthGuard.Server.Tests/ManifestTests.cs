using System.Linq;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace McpOAuthGuard.Server.Tests;

public class ManifestTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ManifestTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ManifestPublishesAuthorizationMetadata()
    {
        using var response = await _client.GetAsync("/.well-known/mcp/manifest.json");
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.Equal("McpOAuthGuard Server", root.GetProperty("name").GetString());

        var authorization = root.GetProperty("authorization");
        Assert.Equal("oauth", authorization.GetProperty("type").GetString());
        var servers = authorization.GetProperty("authorization_servers")
            .EnumerateArray()
            .Select(element => element.GetString())
            .ToArray();

        Assert.Contains("https://dev-mcpoauthguard.us.auth0.com/", servers);
    }

    [Fact]
    public async Task ProtectedResourceMetadataExposesAuthorizationServers()
    {
        using var response = await _client.GetAsync("/.well-known/oauth-protected-resource");
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.Equal("https://localhost:3001/mcp", root.GetProperty("resource").GetString());

        var servers = root.GetProperty("authorization_servers")
            .EnumerateArray()
            .Select(element => element.GetString())
            .ToArray();

        Assert.Contains("https://dev-mcpoauthguard.us.auth0.com/", servers);
    }

    [Fact]
    public async Task UnauthorizedMcpRequestReturnsResourceMetadataPointer()
    {
        using var response = await _client.GetAsync("/mcp/sse");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        Assert.True(response.Headers.TryGetValues("WWW-Authenticate", out var values));
        var header = values.Single();
        Assert.Contains("resource_metadata=\"http://localhost/.well-known/oauth-protected-resource\"", header);
    }
}

