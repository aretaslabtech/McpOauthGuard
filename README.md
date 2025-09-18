# McpOAuthGuard

Conjunto de utilidades de seguridad y un servidor MCP básico construido con .NET 8.

## Proyectos

- `src/McpOAuthGuard`: biblioteca con utilidades compartidas y extensiones de autenticación MCP reutilizables.
- `src/McpOAuthGuard.Server`: servidor MCP HTTP (SSE) asegurado con OAuth 2.1 usando las extensiones compartidas.
- `tests/McpOAuthGuard.Server.Tests`: pruebas de integración ligeras sobre el servidor HTTP.

## Requisitos

- .NET SDK 8.0 o superior

## Configuración de Auth0

1. Crea una API en Auth0 y anota:
   - `Domain` (por ejemplo `dev-mcpoauthguard.us.auth0.com`).
   - `Identifier` de la API (usado como `Audience`).
2. Opcional: registra un cliente confidencial y habilita PKCE + indicadores `resource`.
3. Configura variables de entorno o edita `src/McpOAuthGuard.Server/appsettings.json`:

```powershell
$env:Auth0__Domain = "dev-mcpoauthguard.us.auth0.com"
$env:Auth0__Audience = "https://tu-api.example/mcp"
$env:Auth0__AuthorizationServerUrl = "https://dev-mcpoauthguard.us.auth0.com/"
$env:Auth0__Resource = "https://tu-api.example/mcp"
# Solo para desarrollo sin validación criptográfica real
$env:Auth0__DisableJwtValidation = "true"
```

- `Auth0:ProtectedResourceMetadata` permite personalizar la URL publicada en `WWW-Authenticate` (por defecto `/.well-known/oauth-protected-resource`).
- Establece `Auth0:DisableJwtValidation` en `false` para entornos productivos.

## Endpoints publicados

- `/.well-known/mcp/manifest.json`: manifiesto MCP con metadatos de autorización.
- `/.well-known/oauth-protected-resource`: metadata RFC 9728 con los authorization servers.
- `/mcp`: transporte HTTP/SSE del MCP (requiere `Authorization: Bearer <token>`).

## Comandos rápidos

```powershell
dotnet restore
dotnet build
dotnet test
# Desarrollo local
dotnet run --project src/McpOAuthGuard.Server --urls http://localhost:3001
```

## Flujo de autorización

- Las peticiones sin token a `/mcp` responden con `401` + cabecera `WWW-Authenticate` que incluye `resource_metadata`.
- Los clientes deben resolver `/.well-known/oauth-protected-resource`, descubrir el authorization server y ejecutar OAuth 2.1 con el parámetro `resource` apuntando al URI canónico configurado.
- Todas las peticiones al transporte MCP deben enviar `Authorization: Bearer <access-token>` válido para el recurso configurado.

## Reutilización de la extensión

Las extensiones reutilizables viven en `McpOAuthGuard.Authentication`. En otro servidor MCP puedes hacer:

```csharp
builder.Services.AddMcpOAuthGuardAuth(builder.Configuration);

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

var metadata = app.Services.GetRequiredService<McpAuthorizationMetadata>();
app.MapMcp(metadata.TransportPath).RequireAuthorization();
app.MapMcpOAuthGuardWellKnown();
```

Personaliza `McpAuthorizationOptions` para ajustar nombre del servidor, realm o rutas, y proporciona tus propios valores de configuración (`Auth0:*` o equivalentes) para otros proveedores OAuth.

## Manejo de errores

| Código | Descripción             | Uso                                               |
|-------|-------------------------|---------------------------------------------------|
| 400   | Bad Request             | Malformed authorization request.                 |
| 401   | Unauthorized            | Authorization requerida o token inválido.        |
| 403   | Forbidden               | Alcances inválidos o permisos insuficientes.     |
| 429   | Too Many Requests       | Límites de cuota o rate superados.               |
| 500   | Internal Server Error   | Error inesperado del servidor; revisar los logs. |

## Consideraciones de seguridad

Implementaciones **DEBEN** seguir las mejores prácticas de OAuth 2.1 (Sección 7 "Security Considerations"). Resumen de la revisión MCP 2025-06-18:

- **Vinculación y validación de audiencia.** Clientes MCP **DEBEN** incluir `resource` en las solicitudes (RFC 8707). Servidores MCP **DEBEN** validar que el token fue emitido para ellos y evitar "token passthrough".
- **Robo de tokens.** Clientes y servidores **DEBEN** proteger el almacenamiento de tokens (OAuth 2.1 §7.1). Los servidores de autorización **DEBERÍAN** emitir tokens de corta duración y **DEBEN** rotar refresh tokens para clientes públicos.
- **Seguridad de la comunicación.** Todos los endpoints del authorization server **DEBEN** ir sobre HTTPS y las URIs de redirección **DEBEN** ser `localhost` o HTTPS (OAuth 2.1 §1.5).
- **Protección del authorization code.** Clientes MCP **DEBEN** implementar PKCE (OAuth 2.1 §7.5.2) para impedir la interceptación o inyección de códigos.
- **Open redirect.** Las URIs de redirección **DEBEN** registrarse y validarse de forma exacta; los clientes **DEBERÍAN** usar `state`; los servidores **DEBEN** seguir OAuth 2.1 §7.12.2 para evitar redirecciones maliciosas.
- **Confused deputy.** Servidores MCP que actúan como proxy **DEBEN** obtener consentimiento explícito antes de reenviar a terceros y **NO DEBEN** reutilizar tokens entrantes para otros servicios.
- **Restricción de privilegios del access token.** Servidores MCP **DEBEN** validar tokens según OAuth 2.1 §5.2, aceptando solo tokens emitidos para ellos y nunca reenviándolos aguas abajo; los clientes **DEBEN** usar `resource` para ligar el token al recurso previsto.

La herramienta `normalize_text` reutiliza `GuardUtilities.Normalize` para normalizar cadenas antes de compararlas.

