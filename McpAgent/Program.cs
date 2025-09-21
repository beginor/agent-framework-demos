using System.ClientModel;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

using ModelContextProtocol.Client;

using OpenAI;

namespace McpAgent;

public static class Program {

    public static async Task Main(string[] args) {
        var loggerFactory = LoggerFactory.Create(builder => {
            builder.AddConsole();
            // builder.AddConsole()
        });

        var logger = loggerFactory.CreateLogger(typeof(Program));

        var mcpClient = await McpClientFactory.CreateAsync(
            new SseClientTransport(new SseClientTransportOptions {
                Endpoint = new Uri("http://localhost:5000")
            })
        );
        var mcpTools = await mcpClient.ListToolsAsync();

        foreach (var tool in mcpTools) {
            Console.WriteLine($"Tool: {tool.Name}, {tool.Description}, {tool.AdditionalProperties}");
        }

        var options = new OpenAIClientOptions {
            Endpoint = new Uri("http://127.0.0.1:8014/v1/")
        };
        var client = new OpenAIClient(
            new ApiKeyCredential("1234567890"),
            options
        ).GetChatClient("gpt-oss-20b");

        var chatClient = client.AsIChatClient().AsBuilder().Build();
        List<ChatMessage> messages = [];

        while (true) {
            Console.Write("Q: ");
            var question = Console.ReadLine();
            messages.Add(new ChatMessage(ChatRole.User, question));

            var stream = chatClient.GetStreamingResponseAsync(
                messages,
                new ChatOptions { Tools = [.. mcpTools], ToolMode = ChatToolMode.Auto }
            );

            List<ChatResponseUpdate> updates = [];

            await foreach (var update in stream) {
                Console.Write(update);
                updates.Add(update);
            }

            Console.WriteLine();
            messages.AddMessages(updates);
        }

    }

}
