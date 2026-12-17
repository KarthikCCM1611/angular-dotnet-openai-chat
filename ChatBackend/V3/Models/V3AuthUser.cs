namespace ChatBackend.V3.Models;

public sealed record V3AuthUser(
    string Id,
    string Email,
    string NormalizedEmail,
    string PasswordHash);
