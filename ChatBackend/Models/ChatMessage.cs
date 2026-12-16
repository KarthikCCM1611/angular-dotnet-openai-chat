namespace ChatBackend.Models;

/// <summary>A message in a chat conversation.</summary>
public sealed record ChatMessage
{
    public string Role { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
}
