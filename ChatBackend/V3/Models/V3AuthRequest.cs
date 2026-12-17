using System.ComponentModel.DataAnnotations;

namespace ChatBackend.V3.Models;

public sealed record V3AuthRequest
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;
}
