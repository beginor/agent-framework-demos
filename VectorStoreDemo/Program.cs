using System.ClientModel;

using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

using OpenAI;

var apiKey = Environment.GetEnvironmentVariable("MODEL_SCOPE_API_KEY");
var baseUrl = Environment.GetEnvironmentVariable("MODEL_SCOPE_BASE_URL");
// var model = "Qwen/Qwen3-235B-A22B-Thinking-2507";
var model = "ZhipuAI/GLM-4.6";

var openai = new OpenAIClient(
    new ApiKeyCredential(apiKey!),
    new OpenAIClientOptions {
        Endpoint = new Uri(baseUrl!)
    }
);
var chat = openai.GetChatClient(model).AsIChatClient();

var searchTool = new HostedFileSearchTool {
    // searchTool.Name = "Vector Search Tool";
    Inputs = new List<AIContent> {
        new HostedVectorStoreContent("my-vector-store-id")
    }
};

var agentOptions = new ChatClientAgentRunOptions(
    new ChatOptions {
        ToolMode = ChatToolMode.RequireAny,
        AllowMultipleToolCalls = false,
        Tools = [searchTool]
    }
);

var messages = new List<ChatMessage> {
    new (ChatRole.User, "使用文件搜索工具搜索并回答： 广州市2025年的GDP是多少？")
};

var loggerFactory = LoggerFactory.Create(logging => {
    logging.AddConsole().SetMinimumLevel(LogLevel.Debug);
});


var agent = new ChatClientAgent(
    chat,
    "you are a helpful agent",
    "demo agent",
    "vector store demo agent",
    loggerFactory: loggerFactory
);

var session = await agent.GetNewSessionAsync();

var result = await agent.RunAsync(messages, session, agentOptions);
Console.WriteLine(result.Text);

// var streaming = agent.RunStreamingAsync(messages, agent.GetNewThread(), agentOptions);

// var jsonOpts = new JsonSerializerOptions {
//        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
//        WriteIndented = false,
//        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
//    };
//
// await foreach(var update in streaming.ConfigureAwait(false)) {
//     Console.WriteLine(JsonSerializer.Serialize(update.Contents, jsonOpts));
// }
