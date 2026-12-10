using System.ClientModel;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.OpenAI;
using Microsoft.Extensions.AI;

using OpenAI;

namespace AgentDemo;

/// <summary>
/// 如何使用 TextSearchProvider 为 AI 代理添加检索增强生成（RAG）功能。这里展示了搜索函数的模拟实现，该实现可替换为任何自定义搜索逻辑，以查询任何外部知识库。
/// </summary>
internal static class AgentContextProviderBase {

    public static async Task DemoAsnc(string apiKey, string endpoint, string modelName) {
        var clientOptions = new OpenAIClientOptions { Endpoint = new Uri(endpoint) };
        var openaiClient = new OpenAIClient(new ApiKeyCredential(apiKey), clientOptions);
        var chatClient = openaiClient.GetChatClient(modelName)
            .AsIChatClient()
            .AsBuilder()
            .Build();

        AIAgent agent = chatClient.AsAIAgent(
            new ChatClientAgentOptions {
                // Instructions = "你是产品咨询客服，优先参考搜索结果回答，回答时注明信息来源", // 给Agent的角色提示
                Name = "ProductConsultAgent",
                // AIContextProviderFactory = ctx => new TextSearchProvider(
                //     MockSearchAsync,
                //     ctx.SerializedState,
                //     ctx.JsonSerializerOptions,
                //     new TextSearchProviderOptions() {
                //         //在每次模型调用前调用自定义搜索函数，并将结果注入模型上下文中。
                //         SearchTime = TextSearchProviderOptions.TextSearchBehavior.BeforeAIInvoke,
                //         RecentMessageMemoryLimit = 6, // 上下文记忆限制：保留最近6条消息，避免关键词提取混乱
                //     }
                // )
            }
        );
        var session = await agent.CreateSessionAsync();
        while (true) {
            var userInput = Console.ReadLine();
            if (userInput == "Exit") {
                break;
            }
            var response = await agent.RunAsync(userInput!, session);
            Console.WriteLine($"Agent Output：{response}\n");
        }

        // 模拟搜索函数（相当于“词典查询逻辑”，可替换为真实知识库对接）
        static Task<IEnumerable<TextSearchProvider.TextSearchResult>> MockSearchAsync(string query, CancellationToken cancellationToken) {
            List<TextSearchProvider.TextSearchResult> results = new();
            if (query.Contains("return", StringComparison.OrdinalIgnoreCase) || query.Contains("refund", StringComparison.OrdinalIgnoreCase)) {
                results.Add(
                    new TextSearchProvider.TextSearchResult {
                        SourceName = "Contoso Outdoors Return Policy",
                        SourceLink = "https://contoso.com/policies/returns",
                        Text = "Customers may return any item within 30 days of delivery. Items should be unused and include original packaging. Refunds are issued to the original payment method within 5 business days of inspection."
                    }
                );
            }
            if (query.Contains("shipping", StringComparison.OrdinalIgnoreCase)) {
                results.Add(
                    new TextSearchProvider.TextSearchResult {
                        SourceName = "Contoso Outdoors Shipping Guide",
                        SourceLink = "https://contoso.com/help/shipping",
                        Text = "Standard shipping is free on orders over $50 and typically arrives in 3-5 business days within the continental United States. Expedited options are available at checkout."
                    }
                );
            }
            if (query.Contains("tent", StringComparison.OrdinalIgnoreCase) || query.Contains("fabric", StringComparison.OrdinalIgnoreCase)) {
                results.Add(
                    new TextSearchProvider.TextSearchResult {
                        SourceName = "TrailRunner Tent Care Instructions",
                        SourceLink = "https://contoso.com/manuals/trailrunner-tent",
                        Text = "Clean the tent fabric with lukewarm water and a non-detergent soap. Allow it to air dry completely before storage and avoid prolonged UV exposure to extend the lifespan of the waterproof coating."
                    }
                );
            }
            return Task.FromResult<IEnumerable<TextSearchProvider.TextSearchResult>>(results);
        }
    }
}
