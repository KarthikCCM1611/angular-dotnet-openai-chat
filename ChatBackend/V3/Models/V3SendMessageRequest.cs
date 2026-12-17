namespace ChatBackend.V3.Models;

public sealed record V3SendMessageRequest
{
    public string Message { get; init; } = string.Empty;
}
