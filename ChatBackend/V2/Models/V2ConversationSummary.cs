namespace ChatBackend.V2.Models;

public sealed record V2ConversationSummary(
    Guid Id,
    string Title,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);
