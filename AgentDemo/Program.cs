using System.ClientModel;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.OpenAI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

using OpenAI;

namespace AgentDemo;

public static class Program {

    public static async Task Main(string[] args) {
        var baseUrl = "http://172.21.11.160:10800/v1";
        var apikey = "YOUR_API_KEY";
        var model = "glm-4.7-flash";

        var openaiClient = new OpenAIClient(
            new ApiKeyCredential(apikey),
            new OpenAIClientOptions {
                Endpoint = new Uri(baseUrl)
            });
        var chatClient = openaiClient.GetChatClient(model)
            .AsIChatClient()
            .AsBuilder()
            .Build();

        var agent = chatClient.AsAIAgent(
            new ChatClientAgentOptions {
                Id = "ProductConsultAgent",
                Name = "ProductConsultAgent",
                Description = "提供产品咨询和退货政策信息",
                ChatOptions = new ChatOptions {
                    Instructions = "你是产品咨询客服，优先参考搜索结果回答，回答时注明信息来源",
                },
                AIContextProviderFactory = async (ctx, token) => {
                    return new TextSearchProvider(
                        MockSearchAsync,
                        ctx.SerializedState,
                        ctx.JsonSerializerOptions,
                        new TextSearchProviderOptions {
                            SearchTime = TextSearchProviderOptions.TextSearchBehavior.BeforeAIInvoke,
                            RecentMessageMemoryLimit = 6,
                        }
                    );
                },
            }
        );
        var session = await agent.GetNewSessionAsync();
        while (true) {
            var userInput = Console.ReadLine();
            if (userInput.ToLower() == "exit") {
                break;
            }
            var response = await agent.RunAsync(userInput, session);
            Console.WriteLine($"Agent Output：{response}\n");
        }
    }

    static async Task<IEnumerable<TextSearchProvider.TextSearchResult>> MockSearchAsync(string query, CancellationToken cancellationToken) {
        var results = new List<TextSearchProvider.TextSearchResult>();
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
        return results;
    }

}
