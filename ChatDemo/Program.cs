using System;
using System.ClientModel;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

using OpenAI;
using OpenAI.Responses;
using OpenAI.Chat;
using OpenAI.Models;

namespace ChatDemo;

[Experimental("OPENAI001")]
public static class Program {

    private static readonly string baseUrl = "http://172.21.11.157:20800/v1/";
    private static readonly string model = "qwen4-35b-a3b";
    private static readonly string apiKey = "sk-llama-swap-123";

    // [Experimental("OPENAI001")]
    public static async Task Main(string[] args) {
        if (args.Length == 0) {
            Console.WriteLine("Please choise chat or response");
        }
        if (args[0] == "chat") {
            await ChatAsync();
        }
        else if (args[0] == "response") {
            await ResponseAsync();
        }
        else {
            Console.WriteLine($"unknown mode {args[0]}");
        }
    }

    // [Experimental("OPENAI001")]
    private static async Task ResponseAsync() {
        var client = new ResponsesClient(
            new ApiKeyCredential(apiKey),
            new ResponsesClientOptions {
                Endpoint = new Uri(baseUrl),
                EnableDistributedTracing = false
            }
        );

        var options = new CreateResponseOptions {
            Model = model,
            StreamingEnabled = true,
            ReasoningOptions = new ResponseReasoningOptions {
                ReasoningEffortLevel = ResponseReasoningEffortLevel.High,
                ReasoningSummaryVerbosity = ResponseReasoningSummaryVerbosity.Auto
            },
        };
        options.InputItems.Add(ResponseItem.CreateSystemMessageItem("你是一个乐于助人的智能助手！"));
        options.InputItems.Add(ResponseItem.CreateUserMessageItem("光合作用和细胞呼吸的主要区别是什么？请详细解释。"));
        var streaming = await client.CreateResponseStreamingAsync(options);
        var reasoning = false;
        await foreach (var update in streaming) {
            switch (update) {
                case StreamingResponseReasoningTextDeltaUpdate reasoningText: {
                    if (!reasoning) {
                        reasoning = true;
                        Console.WriteLine("Reasoning:");
                        Console.WriteLine();
                    }
                    Console.Write(reasoningText.Delta);
                    break;
                }
                case StreamingResponseOutputTextDeltaUpdate outputText: {
                    if (reasoning) {
                        reasoning = false;
                        Console.WriteLine();
                        Console.WriteLine("Response:");
                        Console.WriteLine();
                    }
                    Console.Write(outputText.Delta);
                    break;
                }
                case StreamingResponseCompletedUpdate completed:
                    Console.WriteLine();
                    Console.WriteLine("Completed!");
                    Console.WriteLine();
                    break;
            }
        }
    }

    private static async Task ChatAsync() {
        var client = new OpenAIClient(
            new ApiKeyCredential(apiKey),
            new OpenAIClientOptions {
                Endpoint = new Uri(baseUrl),
                EnableDistributedTracing = false,
            }
        );

        var chat = client.GetChatClient(model);

        var messages = new List<ChatMessage> {
            new SystemChatMessage("你是一个乐于助人的智能助手"),
            new UserChatMessage("你是谁？请详细介绍一下")
        };

        var options = new ChatCompletionOptions {
            ReasoningEffortLevel = ChatReasoningEffortLevel.None
        };

        var streaming = chat.CompleteChatStreamingAsync(messages, options).GetAsyncEnumerator();

        while (await streaming.MoveNextAsync()) {
            var update = streaming.Current;
            if (update.ContentUpdate.Count > 0) {
                var content = update.ContentUpdate[0].Text;
                Console.Write(content);
            }
        }
    }

}
