using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using McpOAuthGuard.Authentication;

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

public partial class Program;
