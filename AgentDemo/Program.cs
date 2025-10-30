using System.ClientModel;
using System.Text.Encodings.Web;
using System.Text.Json;

using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using OpenAI;


// var baseUrl = "http://172.21.11.160:10800/v1/";
// var apiKey = "k-1234567890";
// var model = "gpt-oss-20b";

var apiKey = Environment.GetEnvironmentVariable("MODEL_SCOPE_API_KEY");
var baseUrl = Environment.GetEnvironmentVariable("MODEL_SCOPE_BASE_URL");
var model = "Qwen/Qwen3-235B-A22B-Thinking-2507";
// var model = "ZhipuAI/GLM-4.6";

// var baseUrl = "http://127.0.0.1:3000/v1/";
// var apiKey = "k-admin123";
// var model = "qwen3-max";

var openai = new OpenAIClient(
    new ApiKeyCredential(apiKey!),
    new OpenAIClientOptions {
        Endpoint = new Uri(baseUrl!)
    }
);
var chat = openai.GetChatClient(model);

var messages = new List<OpenAI.Chat.ChatMessage> {
    OpenAI.Chat.ChatMessage.CreateUserMessage("hello")
};

var stream = chat.CompleteChatStreamingAsync(messages);

await foreach (var update in stream) {
    Console.WriteLine(update.ToString());
}

// await foreach (var update in stream.GetRawPagesAsync()) {
//     var s = update.GetRawResponse().ContentStream;
//     var reader = new StreamReader(s);
//     while (!reader.EndOfStream) {
//         var line = await reader.ReadLineAsync();
//         Console.WriteLine(line);
//     }
// }

// var result = await chat.CompleteChatAsync(messages);
// Console.WriteLine(result.Value.Content[0].Text);


// var jsonOpts = new JsonSerializerOptions {
//        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
//        WriteIndented = false,
//        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
//    };

// var transport = new HttpClientTransport(
//     new HttpClientTransportOptions {
//         Name = "PostgreSQL Database Tool",
//         Endpoint = new Uri("http://localhost:8000/mcp"),
//         TransportMode = HttpTransportMode.StreamableHttp
//     }
// );
// await transport.ConnectAsync();
// var mcpClient = await McpClient.CreateAsync(
//     transport
// );
// var tools = await mcpClient.ListToolsAsync();

// var agent = new OpenAIChatClientAgent(chat);

// var agentRunOpts = new ChatClientAgentRunOptions {
//     ChatOptions = new ChatOptions {
//         ToolMode = ChatToolMode.Auto,
//         AllowMultipleToolCalls = false,
//         Tools = [..tools]
//     }
// };


// var prompt = """
//              使用 `PostgreSQL Database Tool` 执行下面的 sql 查询数据， 对广州的历年来的 `GDP总量` 进行**详细说明**

//              ```sql
//              select
//                  city_name, index, year, value, unit
//              from planning.ai_community_economy
//              where city_name = '广州' and index = 'GDP总量'
//              order by year desc;
//              ```

//              除文字说明之外， 再根据 **GDP总量** 数据生成一个 echarts 柱状图，x轴为年份，y轴**为对应年**份的 GDP总量， 只需要生成 echarts 图表的配置即可，配置是严格的 json 格式， 不能使用 javascript 代码， 将代码段的类型标记为 `echarts` 。

//              **不要输出 Markdown 标题。**
//              **不要输出 Markdown 标题。**
//              **不要输出 Markdown 标题。**
//              """;

// var stream = agent.RunStreamingAsync(prompt, thread: null, agentRunOpts);

// await foreach (var update in stream) {
//     var text = JsonSerializer.Serialize(update, jsonOpts);
//     Console.WriteLine(text);
//     Console.WriteLine();
// }
