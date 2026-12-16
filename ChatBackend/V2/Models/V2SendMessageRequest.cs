namespace ChatBackend.V2.Models;

public sealed record V2SendMessageRequest
{
    public string Message { get; init; } = string.Empty;
}
