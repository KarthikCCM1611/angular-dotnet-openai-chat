namespace ChatBackend.V3.Models;

public sealed record V3Conversation(
    Guid Id,
    string Title,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    IReadOnlyList<V3ConversationMessage> Messages);
