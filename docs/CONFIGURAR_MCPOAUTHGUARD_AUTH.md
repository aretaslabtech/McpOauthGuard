# Guía de configuración: McpOAuthGuard MCP Auth Extension

Esta guía describe cómo incorporar la extensión `McpOAuthGuard.Authentication` en cualquier servidor MCP basado en ASP.NET Core para publicar endpoints compatibles con la especificación MCP (revisión 2025-06-18) y protegerlos mediante OAuth 2.1 (Auth0 como ejemplo).

---

## 1. Requisitos previos

- .NET SDK 8.0 o superior.
- Un proveedor OAuth 2.1 (Auth0, Azure AD, etc.) con soporte para `resource` indicators.
- Acceso al código del servidor MCP (ASP.NET Core minimal API o similar).

---

## 2. Instalación de la biblioteca

### 2.1 Referencia NuGet

Si publicaste `McpOAuthGuard` en un feed interno/NuGet, agrega la referencia:

```bash
# Dentro de la carpeta del proyecto servidor
dotnet add package McpOAuthGuard
```

### 2.2 Referencia local (monorepo)

Si compartes el código dentro del mismo repositorio, agrega la referencia de proyecto en tu `.csproj`:

```xml
<ItemGroup>
  <ProjectReference Include="..\..\src\McpOAuthGuard\McpOAuthGuard.csproj" />
</ItemGroup>
```

---

## 3. Configuración del proveedor OAuth

Crea una API en Auth0 (o proveedor equivalente) y recoge:

- `Domain` (ej. `dev-mcpoauthguard.us.auth0.com`).
- `Audience` o identificador del recurso (ej. `https://tu-api.example/mcp`).
- Opcional: URL explícita del Authorization Server si difiere del dominio (`AuthorizationServerUrl`).

Define estos valores en `appsettings.json` o variables de entorno:

```json
{
  "Auth0": {
    "Domain": "dev-mcpoauthguard.us.auth0.com",
    "Audience": "https://tu-api.example/mcp",
    "AuthorizationServerUrl": "https://dev-mcpoauthguard.us.auth0.com/",
    "Resource": "https://tu-api.example/mcp",
    "ProtectedResourceMetadata": "/.well-known/oauth-protected-resource"
  }
}
```

> **Solo para desarrollo local**: agrega `"DisableJwtValidation": true` si necesitas desactivar la validación criptográfica de tokens. No usar en producción.

Variables de entorno equivalentes (PowerShell):

```powershell
$env:Auth0__Domain = "dev-mcpoauthguard.us.auth0.com"
$env:Auth0__Audience = "https://tu-api.example/mcp"
$env:Auth0__AuthorizationServerUrl = "https://dev-mcpoauthguard.us.auth0.com/"
$env:Auth0__Resource = "https://tu-api.example/mcp"
# Solo local
$env:Auth0__DisableJwtValidation = "true"
```

---

## 4. Registro en `Program.cs`

Importa el espacio de nombres y registra la extensión:

```csharp
using McpOAuthGuard.Authentication;
using ModelContextProtocol.Server;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

builder.Services.AddMcpOAuthGuardAuth(builder.Configuration);

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

var metadata = app.Services.GetRequiredService<McpAuthorizationMetadata>();
app.MapMcp(metadata.TransportPath).RequireAuthorization();
app.MapMcpOAuthGuardWellKnown();

app.Run();
```

Esto habilita:

- Endpoint MCP asegurado (`/mcp` por defecto) que exige `Authorization: Bearer`.
- Endpoints well-known:
  - `/.well-known/oauth-protected-resource`
  - `/.well-known/mcp/manifest.json`
- Cabecera `WWW-Authenticate` con `resource_metadata` en respuestas 401.

---

## 5. Personalización avanzada

Puedes ajustar la extensión con `McpAuthorizationOptions`:

```csharp
builder.Services.AddMcpOAuthGuardAuth(builder.Configuration, opts =>
{
    opts.ServerName = "Finance MCP Server";
    opts.Description = "Servidor MCP para operaciones financieras";
    opts.TransportPath = "/finance/mcp";
    opts.ManifestPath = "/.well-known/finance/manifest.json";
    opts.Realm = "Finance-MCP";
});
```

La extensión calcula automáticamente el recurso canónico usando `Auth0:Resource` (prioritario) o `Auth0:Audience`. Si necesitas múltiples recursos, crea instancias separadas del servidor MCP u otro pipeline.

---

## 6. Validaciones incluidas

- **Issuer/Audience/Lifetime/SigningKey**: validados por defecto cuando `DisableJwtValidation` es `false`.
- **Audiencia del recurso**: el `OnTokenValidated` verifica que el `aud` del token coincida con el recurso configurado.
- **HTTPS obligatorio**: `RequireHttpsMetadata` es `true` por defecto.
- **WWW-Authenticate**: la cabecera indica el recurso metadata para discovery según RFC 9728.

---

## 7. Verificación rápida

1. **Compilación y pruebas**:
   ```bash
   dotnet build
   dotnet test
   ```
2. **Ejecuta el servidor**:
   ```bash
   dotnet run --project src/YourServer --urls https://localhost:5001
   ```
3. **Comprueba 401 + cabecera**:
   ```bash
   curl -i https://localhost:5001/mcp
   ```
   Debes ver `401 Unauthorized` y `WWW-Authenticate: Bearer ... resource_metadata="https://localhost:5001/.well-known/oauth-protected-resource"`.
4. **Consulta el manifiesto**:
   ```bash
   curl https://localhost:5001/.well-known/mcp/manifest.json
   ```
5. **Token válido**: utiliza una herramienta (Postman, script) para obtener un access token de Auth0 usando `resource=https://tu-api.example/mcp` y envíalo en la cabecera `Authorization: Bearer <token>`.

---

## 8. Solución de problemas comunes

| Síntoma | Posible causa | Resolución |
|---------|---------------|------------|
| 401 sin `WWW-Authenticate` | La petición no pasa por la middleware de autenticación | Verifica `app.UseAuthentication()` y el orden en pipeline. |
| 401 con `Token audience does not match configured resource.` | El token tiene un `aud` distinto | Ajusta `Auth0__Resource`/`Audience` o solicita token para el recurso correcto. |
| 403 Forbidden | Scope insuficiente | Revisa la configuración de la API en Auth0 y asigna scopes apropiados. |
| 500 Internal Error | Falta configuración o Authority inválida | Confirma `Domain` y `AuthorizationServerUrl`. |
| Los endpoints well-known devuelven 404 | No se llamó `app.MapMcpOAuthGuardWellKnown()` | Asegura que la extensión se mapee tras `UseAuthentication/UseAuthorization`. |

---

## 9. Buenas prácticas de seguridad

- **Nunca** actives `DisableJwtValidation` en producción.
- Usa certificados válidos/HTTPS tanto para el servidor MCP como para el Authorization Server.
- Mantén tokens y refresh tokens fuera de logs y almacenamiento inseguro.
- Si el servidor MCP actúa como proxy a otros servicios, solicita tokens propios para cada servicio (no reenvíes el token del cliente MCP).
- Revisa periódicamente la especificación MCP para cambios en metadatos o requisitos de seguridad.

---

## 10. Recursos adicionales

- Especificación MCP 2025-06-18 (autorización): <https://modelcontextprotocol.io/specification/2025-06-18/basic/>
- OAuth 2.1 draft: <https://datatracker.ietf.org/doc/html/draft-ietf-oauth-v2-1-13>
- Resource Indicators (RFC 8707): <https://www.rfc-editor.org/rfc/rfc8707>
- Auth0: guía de APIs protegidas: <https://auth0.com/docs/get-started/apis>

---

Con esto tu servidor MCP queda protegido y alineado con los lineamientos de la especificación MCP más reciente, listo para ser reutilizado en múltiples proyectos.

