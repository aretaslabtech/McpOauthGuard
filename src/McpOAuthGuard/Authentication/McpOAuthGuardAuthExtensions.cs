using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace McpOAuthGuard.Authentication;

public static class McpOAuthGuardAuthExtensions
{
    public static IServiceCollection AddMcpOAuthGuardAuth(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<McpAuthorizationOptions>? configure = null)
    {
        JwtSecurityTokenHandler.DefaultMapInboundClaims = false;

        var options = new McpAuthorizationOptions();
        configure?.Invoke(options);

        var providerSettings = new McpAuthProviderSettings();
        configuration.GetSection(options.AuthSectionName).Bind(providerSettings);

        NormalizeProviderSettings(providerSettings);

        var metadata = BuildMetadata(options, providerSettings);

        services.AddSingleton(metadata);
        services.AddSingleton(providerSettings);

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwtOptions =>
            {
                ConfigureJwtBearer(jwtOptions, options, providerSettings, metadata);
            });

        services.AddAuthorization();

        return services;
    }

    public static IEndpointRouteBuilder MapMcpOAuthGuardWellKnown(this IEndpointRouteBuilder app)
    {
        var metadataDescriptor = app.ServiceProvider.GetRequiredService<McpAuthorizationMetadata>();

        app.MapGet(
            metadataDescriptor.ResourceMetadataPath,
            (HttpContext context) =>
            {
                var resource = ResolveResource(metadataDescriptor, context);
                var payload = new
                {
                    resource,
                    authorization_servers = metadataDescriptor.AuthorizationServers
                };

                return Results.Json(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            });

        app.MapGet(
            metadataDescriptor.ManifestPath,
            (HttpContext context) =>
            {
                var resource = ResolveResource(metadataDescriptor, context);
                var ssePath = metadataDescriptor.TransportPath.TrimEnd('/') + "/sse";

                var manifest = new
                {
                    name = metadataDescriptor.ServerName,
                    version = metadataDescriptor.Version,
                    description = metadataDescriptor.Description,
                    authorization = new
                    {
                        type = "oauth",
                        resource,
                        authorization_servers = metadataDescriptor.AuthorizationServers
                    },
                    transports = new
                    {
                        sse = new
                        {
                            url = ssePath
                        }
                    }
                };

                return Results.Json(manifest, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            });

        return app;
    }

    private static void ConfigureJwtBearer(
        JwtBearerOptions jwtOptions,
        McpAuthorizationOptions options,
        McpAuthProviderSettings providerSettings,
        McpAuthorizationMetadata metadata)
    {
        jwtOptions.RequireHttpsMetadata = providerSettings.RequireHttpsMetadata ?? true;

        var authority = DetermineAuthority(providerSettings);
        if (!string.IsNullOrWhiteSpace(authority))
        {
            jwtOptions.Authority = authority;
        }

        if (!string.IsNullOrWhiteSpace(providerSettings.Audience))
        {
            jwtOptions.Audience = providerSettings.Audience;
        }

        var disableValidation = providerSettings.DisableJwtValidation ?? false;
        if (disableValidation)
        {
            var configuration = new OpenIdConnectConfiguration
            {
                Issuer = jwtOptions.Authority?.TrimEnd('/')
            };

            jwtOptions.Configuration = configuration;
            jwtOptions.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
            jwtOptions.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateAudience = false,
                ValidateIssuer = false,
                ValidateLifetime = false,
                ValidateIssuerSigningKey = false,
                SignatureValidator = (token, parameters) => new JwtSecurityToken(token)
            };
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(jwtOptions.Audience))
            {
                jwtOptions.TokenValidationParameters.ValidAudience = jwtOptions.Audience;
                jwtOptions.TokenValidationParameters.ValidateAudience = true;
            }

            if (!string.IsNullOrWhiteSpace(jwtOptions.Authority))
            {
                jwtOptions.TokenValidationParameters.ValidIssuer = jwtOptions.Authority.TrimEnd('/');
                jwtOptions.TokenValidationParameters.ValidateIssuer = true;
            }

            jwtOptions.TokenValidationParameters.ValidateLifetime = true;
            jwtOptions.TokenValidationParameters.ValidateIssuerSigningKey = true;
        }

        var events = new JwtBearerEvents
        {
            OnChallenge = context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;

                var metadataUrl = BuildAbsoluteUrl(
                    context.HttpContext.Request.Scheme,
                    context.HttpContext.Request.Host.ToUriComponent(),
                    metadata.ResourceMetadataPath);

                var headerValue = $"Bearer realm=\"{options.Realm}\", error=\"invalid_token\", resource_metadata=\"{metadataUrl}\"";
                context.Response.Headers["WWW-Authenticate"] = headerValue;
                return Task.CompletedTask;
            }
        };

        if (!disableValidation && !string.IsNullOrWhiteSpace(metadata.CanonicalResource))
        {
            events.OnTokenValidated = context =>
            {
                if (context.SecurityToken is JwtSecurityToken jwt)
                {
                    var matchesAudience = jwt.Audiences.Any(a => string.Equals(a, metadata.CanonicalResource, StringComparison.OrdinalIgnoreCase));
                    if (!matchesAudience)
                    {
                        context.Fail("Token audience does not match configured resource.");
                    }
                }

                return Task.CompletedTask;
            };
        }

        jwtOptions.Events = events;
    }

    private static void NormalizeProviderSettings(McpAuthProviderSettings providerSettings)
    {
        if (string.IsNullOrWhiteSpace(providerSettings.AuthorizationServerUrl) && !string.IsNullOrWhiteSpace(providerSettings.Domain))
        {
            providerSettings.AuthorizationServerUrl = $"https://{providerSettings.Domain.TrimEnd('/')}/";
        }
    }

    private static McpAuthorizationMetadata BuildMetadata(McpAuthorizationOptions options, McpAuthProviderSettings providerSettings)
    {
        var canonicalResource = !string.IsNullOrWhiteSpace(providerSettings.Resource)
            ? providerSettings.Resource
            : providerSettings.Audience;

        var authorizationServers = !string.IsNullOrWhiteSpace(providerSettings.AuthorizationServerUrl)
            ? new[] { providerSettings.AuthorizationServerUrl }
            : Array.Empty<string>();

        return new McpAuthorizationMetadata
        {
            Realm = options.Realm,
            TransportPath = options.TransportPath,
            ResourceMetadataPath = options.ResourceMetadataPath,
            ManifestPath = options.ManifestPath,
            ServerName = options.ServerName,
            Description = options.Description,
            Version = options.Version,
            CanonicalResource = canonicalResource,
            AuthorizationServers = authorizationServers
        };
    }

    private static string DetermineAuthority(McpAuthProviderSettings providerSettings)
    {
        if (!string.IsNullOrWhiteSpace(providerSettings.AuthorizationServerUrl))
        {
            return providerSettings.AuthorizationServerUrl.TrimEnd('/') + "/";
        }

        return !string.IsNullOrWhiteSpace(providerSettings.Domain)
            ? $"https://{providerSettings.Domain.TrimEnd('/')}/"
            : string.Empty;
    }

    private static string ResolveResource(McpAuthorizationMetadata metadata, HttpContext context)
    {
        if (!string.IsNullOrWhiteSpace(metadata.CanonicalResource))
        {
            return metadata.CanonicalResource;
        }

        return BuildAbsoluteUrl(
            context.Request.Scheme,
            context.Request.Host.ToUriComponent(),
            metadata.TransportPath);
    }

    private static string BuildAbsoluteUrl(string scheme, string host, string path)
    {
        if (Uri.TryCreate(path, UriKind.Absolute, out var absolute))
        {
            return absolute.ToString();
        }

        if (!path.StartsWith('/'))
        {
            path = "/" + path;
        }

        return $"{scheme}://{host}{path}";
    }
}

