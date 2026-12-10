using System.ClientModel;
using System.Diagnostics.CodeAnalysis;

using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

using OpenAI.Responses;

namespace AgentDemo;

[Experimental("OPENAI001")]
public static class Program {

    public static async Task Main(string[] args) {
        var baseUrl = "http://127.0.0.1:10800/v1";
        var apikey = "sk-123456";
        var model = "h20/large";

        var openaiClient = new ResponsesClient(
            new ApiKeyCredential(apikey),
            new ResponsesClientOptions {
                Endpoint = new Uri(baseUrl)
            });

        var agent = openaiClient.AsIChatClientWithStoredOutputDisabled(model).AsAIAgent(
            new ChatClientAgentOptions {
                Id = "ProductConsultAgent",
                Name = "ProductConsultAgent",
                Description = "提供产品咨询和退货政策信息",
                ChatOptions = new ChatOptions {
                    Instructions = "你是产品咨询客服，优先参考搜索结果回答，回答时注明信息来源",
                    // Ask the model to think and return a reasoning summary.
                    Reasoning = new ReasoningOptions {
                        Effort = ReasoningEffort.Low,
                        Output = ReasoningOutput.Summary,
                    },
                    // The local gateway is stateless: it does not persist responses, so the client
                    // must not send previous_response_id on the next turn.
                    RawRepresentationFactory = _ => new CreateResponseOptions {
                        StoredOutputEnabled = false,
                    },
                },
                AIContextProviders = [
                    new TextSearchProvider(
                        MockSearchAsync,
                        new TextSearchProviderOptions {
                            SearchTime = TextSearchProviderOptions.TextSearchBehavior.BeforeAIInvoke,
                            RecentMessageMemoryLimit = 6,
                        }
                    )
                ],
            }
        );
        var session = await agent.CreateSessionAsync();
        while (true) {
            var userInput = Console.ReadLine();
            if (userInput.ToLower() == "exit") {
                break;
            }
            var inReasoning = false;
            var inAnswer = false;
            await foreach (var update in agent.RunStreamingAsync(userInput, session)) {
                foreach (var content in update.Contents) {
                    switch (content) {
                        case TextReasoningContent reasoning:
                            if (!inReasoning) {
                                Console.WriteLine("Reasoning：");
                                inReasoning = true;
                            }
                            Console.Write(reasoning.Text);
                            break;
                        case TextContent text:
                            if (!inAnswer) {
                                Console.WriteLine(inReasoning ? "\nAgent Output：" : "Agent Output：");
                                inAnswer = true;
                            }
                            Console.Write(text.Text);
                            break;
                    }
                }
            }
            Console.WriteLine("\n");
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
