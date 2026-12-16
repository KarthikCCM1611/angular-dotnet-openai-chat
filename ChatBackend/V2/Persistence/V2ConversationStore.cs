using System.Text.Json;
using ChatBackend.Logging;
using ChatBackend.V2.Models;

namespace ChatBackend.V2.Persistence;

public sealed class V2ConversationStore(
    IHostEnvironment environment,
    ILogger<V2ConversationStore> logger)
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _filePath = Path.Combine(
        environment.ContentRootPath,
        "Data",
        "v2-conversations.json");
    private List<V2Conversation>? _conversations;
    private readonly Dictionary<Guid, V2Conversation> _conversationCache = [];

    public async Task<IReadOnlyList<V2ConversationSummary>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var loadedFromFile = await LoadAsync(cancellationToken);
            var dataSource = loadedFromFile
                ? "local-file"
                : _conversations!.Count == 0
                    ? "empty-store"
                    : "memory-cache";
            await LogConversationReadAsync("list-conversations", null, dataSource);
            return _conversations!
                .OrderByDescending(conversation => conversation.UpdatedAtUtc)
                .Select(conversation => new V2ConversationSummary(
                    conversation.Id,
                    conversation.Title,
                    conversation.CreatedAtUtc,
                    conversation.UpdatedAtUtc))
                .ToArray();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<V2Conversation> CreateAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await LoadAsync(cancellationToken);
            var now = DateTimeOffset.UtcNow;
            var conversation = new V2Conversation(
                Guid.NewGuid(),
                "New conversation",
                now,
                now,
                []);
            var updated = new List<V2Conversation>(_conversations!) { conversation };
            await SaveAsync(updated, cancellationToken);
            _conversations = updated;
            _conversationCache[conversation.Id] = conversation;
            return conversation;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<V2Conversation?> GetAsync(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var cachedConversation = _conversationCache.GetValueOrDefault(conversationId);
            var loadedFromFile = await LoadAsync(cancellationToken);
            var conversation = cachedConversation
                ?? _conversationCache.GetValueOrDefault(conversationId);
            var dataSource = conversation is null
                ? "not-found"
                : cachedConversation is not null || !loadedFromFile
                    ? "memory-cache"
                    : "local-file";
            await LogConversationReadAsync("get-conversation", conversationId, dataSource);
            return conversation;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<V2Conversation?> RenameAsync(
        Guid conversationId,
        string title,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await LoadAsync(cancellationToken);
            var index = _conversations!.FindIndex(
                conversation => conversation.Id == conversationId);
            if (index < 0)
            {
                return null;
            }

            var updated = _conversations[index] with
            {
                Title = title
            };
            var updatedConversations = new List<V2Conversation>(_conversations);
            updatedConversations[index] = updated;
            await SaveAsync(updatedConversations, cancellationToken);
            _conversations = updatedConversations;
            _conversationCache[updated.Id] = updated;
            return updated;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<V2Conversation?> AppendMessageAsync(
        Guid conversationId,
        string role,
        string content,
        CancellationToken cancellationToken,
        bool isPartial = false)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await LoadAsync(cancellationToken);
            var index = _conversations!.FindIndex(
                conversation => conversation.Id == conversationId);
            if (index < 0)
            {
                return null;
            }

            var current = _conversations[index];
            var now = DateTimeOffset.UtcNow;
            var title = current.Messages.Count == 0
                && current.Title == "New conversation"
                && role == "user"
                ? CreateTitle(content)
                : current.Title;
            var updated = current with
            {
                Title = title,
                UpdatedAtUtc = now,
                Messages =
                [
                    .. current.Messages,
                    new V2ConversationMessage(role, content, now) { IsPartial = isPartial }
                ]
            };
            var updatedConversations = new List<V2Conversation>(_conversations!);
            updatedConversations[index] = updated;
            await SaveAsync(updatedConversations, cancellationToken);
            _conversations = updatedConversations;
            _conversationCache[updated.Id] = updated;
            return updated;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<V2Conversation?> PrepareRetryAsync(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await LoadAsync(cancellationToken);
            var index = _conversations!.FindIndex(
                conversation => conversation.Id == conversationId);
            if (index < 0)
            {
                return null;
            }

            var current = _conversations[index];
            var messages = current.Messages.ToList();
            if (messages.Count == 0)
            {
                return null;
            }

            if (messages[^1].Role == "assistant" && messages[^1].IsPartial)
            {
                messages.RemoveAt(messages.Count - 1);
            }

            if (messages.Count == 0 || messages[^1].Role != "user")
            {
                return null;
            }

            if (messages.Count == current.Messages.Count)
            {
                return current;
            }

            var updated = current with
            {
                UpdatedAtUtc = DateTimeOffset.UtcNow,
                Messages = messages
            };
            var updatedConversations = new List<V2Conversation>(_conversations!);
            updatedConversations[index] = updated;
            await SaveAsync(updatedConversations, cancellationToken);
            _conversations = updatedConversations;
            _conversationCache[updated.Id] = updated;
            return updated;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> DeleteAsync(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await LoadAsync(cancellationToken);
            var updated = _conversations!
                .Where(conversation => conversation.Id != conversationId)
                .ToList();
            if (updated.Count == _conversations!.Count)
            {
                return false;
            }

            await SaveAsync(updated, cancellationToken);
            _conversations = updated;
            _conversationCache.Remove(conversationId);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<bool> LoadAsync(CancellationToken cancellationToken)
    {
        if (_conversations is not null)
        {
            return false;
        }

        if (!File.Exists(_filePath))
        {
            _conversations = [];
            return false;
        }

        var json = await File.ReadAllTextAsync(_filePath, cancellationToken);
        _conversations = JsonSerializer.Deserialize<List<V2Conversation>>(
            json,
            SerializerOptions) ?? [];
        foreach (var conversation in _conversations)
        {
            _conversationCache[conversation.Id] = conversation;
        }
        return true;
    }

    private Task LogConversationReadAsync(
        string operation,
        Guid? conversationId,
        string dataSource)
    {
        return ChatAuditLog.WriteAsync(
            environment.ContentRootPath,
            new
            {
                TimestampUtc = DateTimeOffset.UtcNow,
                Outcome = "conversation-read",
                Operation = operation,
                DataSource = dataSource,
                CacheHit = dataSource == "memory-cache",
                ConversationId = conversationId
            },
            logger);
    }

    private async Task SaveAsync(
        IReadOnlyList<V2Conversation> conversations,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_filePath)!;
        Directory.CreateDirectory(directory);

        var temporaryPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        var json = JsonSerializer.Serialize(conversations, SerializerOptions);
        await File.WriteAllTextAsync(temporaryPath, json, cancellationToken);
        File.Move(temporaryPath, _filePath, overwrite: true);
    }

    private static string CreateTitle(string message)
    {
        const int maxTitleLength = 60;
        var normalized = message.Trim();
        return normalized.Length <= maxTitleLength
            ? normalized
            : $"{normalized[..maxTitleLength]}...";
    }
}
