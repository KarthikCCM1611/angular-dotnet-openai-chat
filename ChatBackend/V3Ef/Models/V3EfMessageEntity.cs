namespace ChatBackend.V3Ef.Models;

public sealed class V3EfMessageEntity
{
    public int Id { get; set; }

    public Guid ConversationId { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public bool IsPartial { get; set; }

    public V3EfConversationEntity Conversation { get; set; } = null!;
}
