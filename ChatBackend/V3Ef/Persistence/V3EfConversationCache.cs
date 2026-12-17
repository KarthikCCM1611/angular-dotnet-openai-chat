using System.Collections.Concurrent;
using ChatBackend.V3.Models;

namespace ChatBackend.V3Ef.Persistence;

public sealed class V3EfConversationCache
{
    private readonly ConcurrentDictionary<(string UserId, Guid ConversationId), V3Conversation> _items = new();

    public bool TryGet(string userId, Guid conversationId, out V3Conversation? conversation) =>
        _items.TryGetValue((userId, conversationId), out conversation);

    public void Set(string userId, V3Conversation conversation) =>
        _items[(userId, conversation.Id)] = conversation;

    public void Remove(string userId, Guid conversationId) =>
        _items.TryRemove((userId, conversationId), out _);
}
