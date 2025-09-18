Aquí tienes el fichero completo listo para guardar como **`AGENT.md`** en tu repo 👇

---

```markdown
# AGENT.md

## Propósito

Este documento describe cómo desarrollar, versionar, probar y desplegar un MCP en **C#** usando `dotnet` y siguiendo el flujo de trabajo **GitFlow**. Sirve como guía para todos los desarrolladores del equipo.

---

## Tabla de contenido

1. Requisitos previos  
2. Estructura del proyecto  
3. Creación del servidor MCP  
4. Creación de herramientas (tools) MCP  
5. Cliente MCP básico de prueba  
6. Uso de dotnet CLI  
7. Flujo GitFlow  
8. CI/CD  
9. Convenciones de código  
10. Versionado y releases  
11. Uso local / depuración  
12. Despliegue  
13. Recursos útiles  

---

## 1. Requisitos previos

- .NET SDK (versión LTS vigente, ej. .NET 8).  
- SDK MCP para C#: [modelcontextprotocol/csharp-sdk](https://github.com/modelcontextprotocol/csharp-sdk)  
- Git y un repositorio remoto (GitHub/GitLab).  
- Editor/IDE (Visual Studio, Rider o VS Code).  
- CI/CD configurado (ej. GitHub Actions, Azure Pipelines).  

---

## 2. Estructura del proyecto

```

/src
/MyMcpServer
MyMcpServer.csproj
Program.cs
/Tools
EchoTool.cs
/MyMcpClientTests
MyMcpClientTests.csproj
.gitignore
README.md
AGENT.md
.vscode/
mcp.json
ci/
workflows/

````

---

## 3. Creación del servidor MCP

```bash
dotnet new console -n MyMcpServer
cd MyMcpServer
dotnet add package ModelContextProtocol --prerelease
dotnet add package Microsoft.Extensions.Hosting
````

**Program.cs:**

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Server;

var builder = Host.CreateApplicationBuilder(args);

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();
```

---

## 4. Creación de herramientas MCP

```csharp
using System.ComponentModel;
using ModelContextProtocol.Server;

[McpServerToolType]
public static class EchoTool
{
    [McpServerTool, Description("Devuelve el mensaje enviado por el cliente.")]
    public static string Echo(string message) => $"Echo: {message}";
}
```

---

## 5. Cliente MCP básico de prueba

```csharp
using ModelContextProtocol;

var transport = new SomeClientTransport(/* args */);
var client = await McpClient.CreateAsync(transport);

var tools = await client.ListToolsAsync();
var result = await client.CallToolAsync("Echo", new Dictionary<string, object?>
{
    ["message"] = "Hola MCP"
});

Console.WriteLine(result.Content.First(c => c.Type == "text").Text);
```

---

## 6. Uso de dotnet CLI

* `dotnet restore`
* `dotnet build`
* `dotnet run --project src/MyMcpServer`
* `dotnet test`
* `dotnet publish -c Release`

---

## 7. Flujo GitFlow

* **main** → código estable en producción.
* **develop** → integración de features.
* **feature/** → ramas de nuevas funcionalidades desde `develop`.
* **release/** → ramas de preparación de versión desde `develop`.
* **hotfix/** → ramas de emergencia desde `main`.

Políticas:

* PR obligatorios.
* Tests + CI verdes antes de merge.
* Tag en main para releases (`v1.0.0`).

---

## 8. CI/CD

Pipeline sugerido:

1. Restore dependencias
2. Build
3. Test unitarios
4. Análisis estático
5. Package/Publish (NuGet o Docker)
6. Deploy a staging/prod

---

## 9. Convenciones de código

* C# estándar: PascalCase para clases, camelCase para variables.
* Comentarios XML en métodos públicos.
* `.editorconfig` para formato consistente.

---

## 10. Versionado y releases

* SemVer: **MAJOR.MINOR.PATCH**
* Tag de release en `main`: `vX.Y.Z`
* Incrementar versiones según impacto (breaking / feature / bugfix).

---

## 11. Uso local / depuración

Ejecutar:

```bash
dotnet run --project src/MyMcpServer
```

Opcional `mcp.json` en VS Code:

```json
{
  "servers": {
    "local-mcp": {
      "type": "stdio",
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "src/MyMcpServer/MyMcpServer.csproj"
      ]
    }
  }
}
```

---

## 12. Despliegue

* Contenedores Docker recomendados.
* Multi-stage builds para imágenes livianas.
* Variables de entorno para secretos.
* Deploy automatizado vía pipeline CI/CD.

---

## 13. Recursos útiles

* [MCP SDK C#](https://github.com/modelcontextprotocol/csharp-sdk)
* [Blog Microsoft: Crear un servidor MCP en C#](https://devblogs.microsoft.com/dotnet/build-a-model-context-protocol-mcp-server-in-csharp/)
* [Tutorial MCP + Docker + .NET Core](https://medium.com/@ashuvviet/building-mcp-servers-for-genai-applications-with-docker-and-net-core-00a217214ea8)

---

## Versiones del documento

| Versión | Fecha      | Cambios         |
| ------- | ---------- | --------------- |
| 1.0.0   | YYYY-MM-DD | Versión inicial |

```

---

 