namespace ChatBackend.V3Ef.Models;

public sealed class V3EfConversationEntity
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public List<V3EfMessageEntity> Messages { get; set; } = [];
}
