namespace ChatBackend.Models;

/// <summary>Request containing a chat message and prior conversation history.</summary>
public sealed record ChatRequest
{
    public string Message { get; init; } = string.Empty;
    public IReadOnlyList<ChatMessage>? History { get; init; }
}
