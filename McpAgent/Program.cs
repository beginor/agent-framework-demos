using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

using ModelContextProtocol.Client;

var model = "Qwen/Qwen3-Next-80B-A3B-Instruct";
var baseUrl = Environment.GetEnvironmentVariable("MODEL_SCOPE_BASE_URL");
var apiKey = Environment.GetEnvironmentVariable("MODEL_SCOPE_API_KEY");

var builder = Kernel.CreateBuilder().AddOpenAIChatCompletion(
    model,
    new Uri(baseUrl),
    apiKey
);

builder.Services.AddLogging(
    services => services.AddConsole().SetMinimumLevel(LogLevel.Error)
);

var serializeOptions = new JsonSerializerOptions {
   Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
   PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
};

var kernel = builder.Build();

var loggerFactory = kernel.GetRequiredService<ILoggerFactory>();

var transport = new HttpClientTransport(
    new HttpClientTransportOptions {
        Name = "Weather",
        Endpoint = new Uri("http://localhost:5000"),
    },
    loggerFactory
);

await transport.ConnectAsync();
var mcpClient = await McpClient.CreateAsync(
    transport,
    null,
    loggerFactory
);

var tools = await mcpClient.ListToolsAsync();

// foreach (var tool in tools) {
//     Console.Write($"{tool.Name}: {tool.Description}");
// }

kernel.Plugins.AddFromFunctions(
    "Weather",
    tools.Select(tool => tool.AsKernelFunction())
);

var settings = new OpenAIPromptExecutionSettings {
    FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(
        functions: tools.Select(tool => tool.AsKernelFunction()),
        autoInvoke: true,
        options: new FunctionChoiceBehaviorOptions {
            AllowConcurrentInvocation = false,
            AllowParallelCalls = false,
            AllowStrictSchemaAdherence = true,
            // RetainArgumentTypes = true
        }
    ),
    Temperature = 0.2f,
    TopP = 0.8f,
    MaxTokens = 2048,
    ReasoningEffort = "high",
};

// var chatService = kernel.GetRequiredService<IChatCompletionService>();
// chatService.GetChatMessageContentsAsync()

var prompt = "What is the weather in New York?";
var stream = kernel.InvokePromptStreamingAsync(
    prompt,
    new KernelArguments(settings)
);

await foreach (var update in stream) {
    if (update is OpenAIStreamingChatMessageContent chunk) {
        var content = JsonSerializer.Serialize(chunk, serializeOptions);
        Console.WriteLine(content + "\n");
    }
    else {
        Console.WriteLine($"\n\n Unknown update type: {update.GetType()} \n\n");
    }
}
