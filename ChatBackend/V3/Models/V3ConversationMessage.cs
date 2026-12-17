namespace ChatBackend.V3.Models;

public sealed record V3ConversationMessage(
    string Role,
    string Content,
    DateTimeOffset CreatedAtUtc)
{
    public bool IsPartial { get; init; }
}
