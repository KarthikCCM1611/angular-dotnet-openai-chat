using System.ComponentModel.DataAnnotations;

namespace ChatBackend.V3.Models;

public sealed record V3RenameConversationRequest
{
    [Required]
    [StringLength(100)]
    public string Title { get; init; } = string.Empty;
}
