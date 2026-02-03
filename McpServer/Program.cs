using System.Net;
using System.Net.Http.Headers;

using McpServer.Tools;

namespace McpServer;

public static class Program {

    public static void Main(string[] args) {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddHttpContextAccessor()
            .AddMcpServer()
            .WithHttpTransport()
            .WithTools<WeatherTools>();

        builder.Logging.AddConsole(options => {
            options.LogToStandardErrorThreshold = LogLevel.Trace;
        });

        builder.Services.AddHttpClient("WeatherApi", (client) => {
            client.BaseAddress = new Uri("https://api.weather.gov");
            client.DefaultRequestHeaders.UserAgent.Add(
                new ProductInfoHeaderValue("weather-tool", "1.0.0")
            );
        }).ConfigurePrimaryHttpMessageHandler(() => {
            var proxy = new WebProxy("http://127.0.0.1:7890");
            var handler = new HttpClientHandler {
                UseProxy = true,
                Proxy = proxy
            };
            return handler;
        });

        var app = builder.Build();
        app.MapMcp("/api/mcp");

        app.Run();
    }

}
