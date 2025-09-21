using OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.Linq;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Add HttpContextAccessor to access request cancellation token
builder.Services.AddHttpContextAccessor();

// Add OpenAI client service
builder.Services.AddSingleton(sp =>
{
    // Create a client configured to connect to the local OpenAI compatible service
    var client = new ChatClient(
        model: "gpt-4",  // Model name can be adjusted as needed
        credential: new ApiKeyCredential("dummy-key"),  // Key is not used for local service
        options: new OpenAIClientOptions()
        {
            Endpoint = new Uri("http://127.0.0.1:8014")
        });
    return client;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Add streaming endpoint for chat completions
app.MapPost("/chat/stream", async (ChatClient chatClient, ChatRequest request, IHttpContextAccessor contextAccessor) =>
{
    var messages = new List<ChatMessage>();
    
    if (!string.IsNullOrEmpty(request.SystemPrompt))
    {
        messages.Add(new SystemChatMessage(request.SystemPrompt));
    }
    
    foreach (var message in request.Messages)
    {
        messages.Add(new UserChatMessage(message));
    }

    var cancellationToken = contextAccessor.HttpContext?.RequestAborted ?? CancellationToken.None;

    return Results.Stream(async (stream) =>
    {
        AsyncCollectionResult<StreamingChatCompletionUpdate> response = chatClient.CompleteChatStreamingAsync(messages, cancellationToken: cancellationToken);
        
        await foreach (StreamingChatCompletionUpdate chatUpdate in response.WithCancellation(cancellationToken))
        {
            if (chatUpdate.ContentUpdate.Count > 0)
            {
                var content = string.Join("", chatUpdate.ContentUpdate.Select(update => update.Text));
                await stream.WriteAsync(System.Text.Encoding.UTF8.GetBytes(content));
                await stream.FlushAsync();
            }
        }
    }, "text/plain; charset=utf-8");
});

app.Run();

public class ChatRequest
{
    public string? SystemPrompt { get; set; }
    public List<string> Messages { get; set; } = new();
}
