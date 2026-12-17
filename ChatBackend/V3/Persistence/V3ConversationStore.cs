using ChatBackend.V3.Models;
using Microsoft.Data.SqlClient;

namespace ChatBackend.V3.Persistence;

public sealed class V3ConversationStore(V3Database database)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<(string UserId, Guid ConversationId), V3Conversation> _conversationCache = [];

    public async Task<IReadOnlyList<V3ConversationSummary>> GetAllAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await database.EnsureSchemaAsync(cancellationToken);
            await using var connection = await database.OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT Id, Title, CreatedAtUtc, UpdatedAtUtc
                FROM dbo.V3Conversations
                WHERE UserId = @userId
                ORDER BY UpdatedAtUtc DESC;
                """;
            command.Parameters.AddWithValue("@userId", userId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var summaries = new List<V3ConversationSummary>();
            while (await reader.ReadAsync(cancellationToken))
            {
                summaries.Add(new V3ConversationSummary(
                    Guid.Parse(reader.GetString(0)),
                    reader.GetString(1),
                    ReadUtcTimestamp(reader, 2),
                    ReadUtcTimestamp(reader, 3)));
            }
            return summaries;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<V3Conversation> CreateAsync(string userId, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await database.EnsureSchemaAsync(cancellationToken);
            var now = DateTimeOffset.UtcNow;
            var conversation = new V3Conversation(
                Guid.NewGuid(),
                "New conversation",
                now,
                now,
                []);
            await using var connection = await database.OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO dbo.V3Conversations (Id, UserId, Title, CreatedAtUtc, UpdatedAtUtc)
                VALUES (@id, @userId, @title, @created, @updated);
                """;
            command.Parameters.AddWithValue("@id", conversation.Id.ToString());
            command.Parameters.AddWithValue("@userId", userId);
            command.Parameters.AddWithValue("@title", conversation.Title);
            command.Parameters.AddWithValue("@created", conversation.CreatedAtUtc.UtcDateTime);
            command.Parameters.AddWithValue("@updated", conversation.UpdatedAtUtc.UtcDateTime);
            await command.ExecuteNonQueryAsync(cancellationToken);
            _conversationCache[(userId, conversation.Id)] = conversation;
            return conversation;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<V3Conversation?> GetAsync(
        string userId,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            return await GetLockedAsync(userId, conversationId, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<V3Conversation?> RenameAsync(
        string userId,
        Guid conversationId,
        string title,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await database.EnsureSchemaAsync(cancellationToken);
            await using var connection = await database.OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                UPDATE dbo.V3Conversations SET Title = @title
                WHERE Id = @id AND UserId = @userId;
                """;
            command.Parameters.AddWithValue("@title", title);
            command.Parameters.AddWithValue("@id", conversationId.ToString());
            command.Parameters.AddWithValue("@userId", userId);
            if (await command.ExecuteNonQueryAsync(cancellationToken) == 0)
            {
                return null;
            }
            _conversationCache.Remove((userId, conversationId));
            return await GetLockedAsync(userId, conversationId, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<V3Conversation?> AppendMessageAsync(
        string userId,
        Guid conversationId,
        string role,
        string content,
        bool isPartial,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await database.EnsureSchemaAsync(cancellationToken);
            var now = DateTimeOffset.UtcNow;
            await using var connection = await database.OpenConnectionAsync(cancellationToken);
            await using var transaction =
                (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
            await using (var update = connection.CreateCommand())
            {
                update.Transaction = transaction;
                update.CommandText = """
                    UPDATE dbo.V3Conversations
                    SET UpdatedAtUtc = @updated,
                        Title = CASE
                            WHEN Title = 'New conversation' AND @setTitle = 1
                            THEN @newTitle
                            ELSE Title
                        END
                    WHERE Id = @conversationId AND UserId = @userId;
                    """;
                var normalized = content.Trim();
                var title = normalized.Length <= 60 ? normalized : $"{normalized[..60]}...";
                update.Parameters.AddWithValue("@updated", now.UtcDateTime);
                update.Parameters.AddWithValue("@setTitle", role == "user");
                update.Parameters.AddWithValue("@newTitle", title);
                update.Parameters.AddWithValue("@conversationId", conversationId.ToString());
                update.Parameters.AddWithValue("@userId", userId);
                if (await update.ExecuteNonQueryAsync(cancellationToken) == 0)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return null;
                }
            }

            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = transaction;
                insert.CommandText = """
                    INSERT INTO dbo.V3ConversationMessages
                        (ConversationId, Role, Content, CreatedAtUtc, IsPartial)
                    VALUES (@conversationId, @role, @content, @created, @partial);
                    """;
                insert.Parameters.AddWithValue("@conversationId", conversationId.ToString());
                insert.Parameters.AddWithValue("@role", role);
                insert.Parameters.AddWithValue("@content", content);
                insert.Parameters.AddWithValue("@created", now.UtcDateTime);
                insert.Parameters.AddWithValue("@partial", isPartial);
                await insert.ExecuteNonQueryAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
            _conversationCache.Remove((userId, conversationId));
            return await GetLockedAsync(userId, conversationId, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<V3Conversation?> PrepareRetryAsync(
        string userId,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await database.EnsureSchemaAsync(cancellationToken);
            await using var connection = await database.OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT TOP (1) m.Id
                FROM dbo.V3ConversationMessages AS m
                INNER JOIN dbo.V3Conversations AS c ON c.Id = m.ConversationId
                WHERE c.Id = @id
                  AND c.UserId = @userId
                  AND m.Role = 'assistant'
                  AND m.IsPartial = 1
                ORDER BY m.Id DESC;
                """;
            command.Parameters.AddWithValue("@id", conversationId.ToString());
            command.Parameters.AddWithValue("@userId", userId);
            var id = await command.ExecuteScalarAsync(cancellationToken);
            if (id is not int partialId)
            {
                return null;
            }

            await using var delete = connection.CreateCommand();
            delete.CommandText = """
                DELETE FROM dbo.V3ConversationMessages
                WHERE Id = @id AND ConversationId = @conversationId;
                """;
            delete.Parameters.AddWithValue("@id", partialId);
            delete.Parameters.AddWithValue("@conversationId", conversationId.ToString());
            await delete.ExecuteNonQueryAsync(cancellationToken);
            _conversationCache.Remove((userId, conversationId));
            return await GetLockedAsync(userId, conversationId, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> DeleteAsync(
        string userId,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await database.EnsureSchemaAsync(cancellationToken);
            await using var connection = await database.OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM dbo.V3Conversations WHERE Id = @id AND UserId = @userId;";
            command.Parameters.AddWithValue("@id", conversationId.ToString());
            command.Parameters.AddWithValue("@userId", userId);
            var deleted = await command.ExecuteNonQueryAsync(cancellationToken) > 0;
            _conversationCache.Remove((userId, conversationId));
            return deleted;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task UpdateAssistantAsync(
        string userId,
        Guid conversationId,
        string content,
        bool isPartial,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await using var connection = await database.OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                UPDATE dbo.V3ConversationMessages
                SET Content = @content, IsPartial = @partial
                WHERE Id = (
                    SELECT TOP (1) m.Id
                    FROM dbo.V3ConversationMessages AS m
                    INNER JOIN dbo.V3Conversations AS c ON c.Id = m.ConversationId
                    WHERE c.Id = @id
                      AND c.UserId = @userId
                      AND m.Role = 'assistant'
                    ORDER BY m.Id DESC
                );

                UPDATE dbo.V3Conversations
                SET UpdatedAtUtc = @updated
                WHERE Id = @id AND UserId = @userId;
                """;
            command.Parameters.AddWithValue("@content", content);
            command.Parameters.AddWithValue("@partial", isPartial);
            command.Parameters.AddWithValue("@id", conversationId.ToString());
            command.Parameters.AddWithValue("@userId", userId);
            command.Parameters.AddWithValue("@updated", DateTime.UtcNow);
            await command.ExecuteNonQueryAsync(cancellationToken);
            _conversationCache.Remove((userId, conversationId));
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<V3Conversation?> GetLockedAsync(
        string userId,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var cacheKey = (userId, conversationId);
        if (_conversationCache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }
        await database.EnsureSchemaAsync(cancellationToken);
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Title, CreatedAtUtc, UpdatedAtUtc
            FROM dbo.V3Conversations
            WHERE Id = @id AND UserId = @userId;
            """;
        command.Parameters.AddWithValue("@id", conversationId.ToString());
        command.Parameters.AddWithValue("@userId", userId);
        Guid storedId;
        string title;
        DateTimeOffset createdAtUtc;
        DateTimeOffset updatedAtUtc;
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }
            storedId = Guid.Parse(reader.GetString(0));
            title = reader.GetString(1);
            createdAtUtc = ReadUtcTimestamp(reader, 2);
            updatedAtUtc = ReadUtcTimestamp(reader, 3);
        }

        var conversation = new V3Conversation(
            storedId,
            title,
            createdAtUtc,
            updatedAtUtc,
            await ReadMessagesAsync(connection, conversationId, cancellationToken));
        _conversationCache[cacheKey] = conversation;
        return conversation;
    }

    private async Task<IReadOnlyList<V3ConversationMessage>> ReadMessagesAsync(
        SqlConnection connection,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Role, Content, CreatedAtUtc, IsPartial
            FROM dbo.V3ConversationMessages
            WHERE ConversationId = @id
            ORDER BY Id;
            """;
        command.Parameters.AddWithValue("@id", conversationId.ToString());
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var messages = new List<V3ConversationMessage>();
        while (await reader.ReadAsync(cancellationToken))
        {
            messages.Add(new V3ConversationMessage(
                reader.GetString(0),
                reader.GetString(1),
                ReadUtcTimestamp(reader, 2))
            {
                IsPartial = reader.GetBoolean(3)
            });
        }
        return messages;
    }

    private static DateTimeOffset ReadUtcTimestamp(SqlDataReader reader, int ordinal)
    {
        var utc = DateTime.SpecifyKind(reader.GetDateTime(ordinal), DateTimeKind.Utc);
        return new DateTimeOffset(utc);
    }
}
