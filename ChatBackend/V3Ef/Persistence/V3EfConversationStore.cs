using ChatBackend.V3.Models;
using ChatBackend.V3Ef.Models;
using Microsoft.EntityFrameworkCore;

namespace ChatBackend.V3Ef.Persistence;

public sealed class V3EfConversationStore(
    V3EfDbContext dbContext,
    V3EfConversationCache cache)
{
    public async Task<IReadOnlyList<V3ConversationSummary>> GetAllAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var conversations = await dbContext.Conversations
            .AsNoTracking()
            .Where(conversation => conversation.UserId == userId)
            .OrderByDescending(conversation => conversation.UpdatedAtUtc)
            .ToListAsync(cancellationToken);
        return conversations
            .Select(conversation => new V3ConversationSummary(
                conversation.Id,
                conversation.Title,
                ToUtcOffset(conversation.CreatedAtUtc),
                ToUtcOffset(conversation.UpdatedAtUtc)))
            .ToList();
    }

    public async Task<V3Conversation> CreateAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var entity = new V3EfConversationEntity
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "New conversation",
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        dbContext.Conversations.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        var nowOffset = ToUtcOffset(now);
        var conversation = new V3Conversation(entity.Id, entity.Title, nowOffset, nowOffset, []);
        cache.Set(userId, conversation);
        return conversation;
    }

    public async Task<V3Conversation?> GetAsync(
        string userId,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        if (cache.TryGet(userId, conversationId, out var cached))
        {
            return cached;
        }

        var entity = await dbContext.Conversations
            .AsNoTracking()
            .Include(conversation => conversation.Messages)
            .SingleOrDefaultAsync(
                conversation => conversation.Id == conversationId
                    && conversation.UserId == userId,
                cancellationToken);
        if (entity is null)
        {
            return null;
        }

        var conversation = ToConversation(entity);
        cache.Set(userId, conversation);
        return conversation;
    }

    public async Task<V3Conversation?> RenameAsync(
        string userId,
        Guid conversationId,
        string title,
        CancellationToken cancellationToken)
    {
        var entity = await dbContext.Conversations.SingleOrDefaultAsync(
            conversation => conversation.Id == conversationId
                && conversation.UserId == userId,
            cancellationToken);
        if (entity is null)
        {
            return null;
        }

        entity.Title = title;
        await dbContext.SaveChangesAsync(cancellationToken);
        cache.Remove(userId, conversationId);
        return await GetAsync(userId, conversationId, cancellationToken);
    }

    public async Task<V3Conversation?> AppendMessageAsync(
        string userId,
        Guid conversationId,
        string role,
        string content,
        bool isPartial,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var entity = await dbContext.Conversations.SingleOrDefaultAsync(
            conversation => conversation.Id == conversationId
                && conversation.UserId == userId,
            cancellationToken);
        if (entity is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        var now = DateTime.UtcNow;
        entity.UpdatedAtUtc = now;
        if (role == "user" && entity.Title == "New conversation")
        {
            var normalized = content.Trim();
            entity.Title = normalized.Length <= 60 ? normalized : $"{normalized[..60]}...";
        }

        entity.Messages.Add(new V3EfMessageEntity
        {
            Role = role,
            Content = content,
            CreatedAtUtc = now,
            IsPartial = isPartial
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        cache.Remove(userId, conversationId);
        return await GetAsync(userId, conversationId, cancellationToken);
    }

    public async Task<V3Conversation?> PrepareRetryAsync(
        string userId,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var partialMessage = await dbContext.Messages
            .Where(message =>
                message.ConversationId == conversationId
                && message.Conversation.UserId == userId
                && message.Role == "assistant"
                && message.IsPartial)
            .OrderByDescending(message => message.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (partialMessage is null)
        {
            return null;
        }

        dbContext.Messages.Remove(partialMessage);
        await dbContext.SaveChangesAsync(cancellationToken);
        cache.Remove(userId, conversationId);
        return await GetAsync(userId, conversationId, cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        string userId,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var entity = await dbContext.Conversations.SingleOrDefaultAsync(
            conversation => conversation.Id == conversationId
                && conversation.UserId == userId,
            cancellationToken);
        if (entity is null)
        {
            return false;
        }

        dbContext.Conversations.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        cache.Remove(userId, conversationId);
        return true;
    }

    public async Task UpdateAssistantAsync(
        string userId,
        Guid conversationId,
        string content,
        bool isPartial,
        CancellationToken cancellationToken)
    {
        var entity = await dbContext.Conversations
            .Include(conversation => conversation.Messages)
            .SingleOrDefaultAsync(
                conversation => conversation.Id == conversationId
                    && conversation.UserId == userId,
                cancellationToken);
        if (entity is null)
        {
            return;
        }

        var assistantMessage = entity.Messages
            .Where(message => message.Role == "assistant")
            .MaxBy(message => message.Id);
        if (assistantMessage is not null)
        {
            assistantMessage.Content = content;
            assistantMessage.IsPartial = isPartial;
        }

        entity.UpdatedAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        cache.Remove(userId, conversationId);
    }

    private static V3Conversation ToConversation(V3EfConversationEntity entity) =>
        new(
            entity.Id,
            entity.Title,
            ToUtcOffset(entity.CreatedAtUtc),
            ToUtcOffset(entity.UpdatedAtUtc),
            entity.Messages
                .OrderBy(message => message.Id)
                .Select(message => new V3ConversationMessage(
                    message.Role,
                    message.Content,
                    ToUtcOffset(message.CreatedAtUtc))
                {
                    IsPartial = message.IsPartial
                })
                .ToList());

    private static DateTimeOffset ToUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
