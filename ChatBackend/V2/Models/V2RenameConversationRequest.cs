using System.ComponentModel.DataAnnotations;

namespace ChatBackend.V2.Models;

public sealed record V2RenameConversationRequest
{
    [Required]
    [StringLength(100)]
    public string Title { get; init; } = string.Empty;
}
