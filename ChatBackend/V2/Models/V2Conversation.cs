namespace ChatBackend.V2.Models;

public sealed record V2Conversation(
    Guid Id,
    string Title,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    IReadOnlyList<V2ConversationMessage> Messages);
