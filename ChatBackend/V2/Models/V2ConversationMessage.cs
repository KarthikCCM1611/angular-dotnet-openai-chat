namespace ChatBackend.V2.Models;

public sealed record V2ConversationMessage(
    string Role,
    string Content,
    DateTimeOffset CreatedAtUtc)
{
    public bool IsPartial { get; init; }
}
