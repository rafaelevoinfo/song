using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SongMcp;

// O Claude Desktop inicia o processo com um diretório de trabalho qualquer,
// então o appsettings.json é procurado ao lado do executável.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

// No transporte stdio o stdout é exclusivo do protocolo MCP: todo log vai para o stderr.
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services.Configure<SongOptions>(builder.Configuration.GetSection(SongOptions.Secao));
builder.Services.AddSingleton<SongDatabase>();

builder.Services
    .AddMcpServer(o => o.ServerInfo = new() { Name = "song", Version = "0.1.0" })
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();
