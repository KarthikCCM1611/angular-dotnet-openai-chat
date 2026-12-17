namespace ChatBackend.V3.Models;

public sealed record V3ConversationSummary(
    Guid Id,
    string Title,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);
